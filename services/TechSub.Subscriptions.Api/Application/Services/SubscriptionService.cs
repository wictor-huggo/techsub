using TechSub.Subscriptions.Api.Application.DTOs;
using TechSub.Subscriptions.Api.Application.Interfaces;
using TechSub.Subscriptions.Api.Domain.Entities;
using TechSub.Subscriptions.Api.Infrastructure.Messaging;
using TechSub.Shared.Domain;
using TechSub.Shared.Events;
using TechSub.Shared.Exceptions;

namespace TechSub.Subscriptions.Api.Application.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IPlanRepository _planRepository;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(
        ISubscriptionRepository subscriptionRepository,
        IPlanRepository planRepository,
        IMessagePublisher messagePublisher,
        ILogger<SubscriptionService> logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _planRepository = planRepository;
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public async Task<SubscriptionDto> CreateSubscriptionAsync(Guid userId, CreateSubscriptionDto dto)
    {
        // Check if user already has active subscription
        var existingSubscription = await _subscriptionRepository.GetActiveByUserIdAsync(userId);
        if (existingSubscription != null)
        {
            throw new ConflictException("User already has an active subscription");
        }

        // Get plan
        var plan = await _planRepository.GetByIdAsync(dto.PlanId);
        if (plan == null)
        {
            throw new NotFoundException("Plan not found");
        }

        if (!plan.IsActive)
        {
            throw new BusinessException("Plan is not available");
        }

        // Create subscription
        var subscription = new Subscription(userId, dto.PlanId, plan, dto.BillingCycle);
        await _subscriptionRepository.AddAsync(subscription);

        _logger.LogInformation("Subscription created: {SubscriptionId} for user: {UserId} with plan: {PlanName}", 
            subscription.Id, userId, plan.Name);

        // Publish event for billing service to generate invoice if needed
        var subscriptionCreatedEvent = new SubscriptionCreatedEvent
        {
            SubscriptionId = subscription.Id,
            UserId = userId,
            PlanId = dto.PlanId,
            Status = subscription.Status.ToString(),
            Cycle = dto.BillingCycle.ToString(),
            TrialEndsAt = subscription.TrialEndAt
        };

        await _messagePublisher.PublishAsync(subscriptionCreatedEvent);
        _logger.LogInformation("Published SubscriptionCreatedEvent for subscription: {SubscriptionId}", subscription.Id);

        return MapToDto(subscription);
    }

    public async Task<SubscriptionDto?> GetUserActiveSubscriptionAsync(Guid userId)
    {
        var subscription = await _subscriptionRepository.GetActiveByUserIdAsync(userId);
        return subscription != null ? MapToDto(subscription) : null;
    }

    public async Task<List<SubscriptionDto>> GetUserSubscriptionsAsync(Guid userId)
    {
        var subscriptions = await _subscriptionRepository.GetByUserIdAsync(userId);
        return subscriptions.Select(MapToDto).ToList();
    }

    public async Task<SubscriptionDto> ChangePlanAsync(Guid userId, ChangePlanDto dto)
    {
        var subscription = await _subscriptionRepository.GetActiveByUserIdAsync(userId);
        if (subscription == null)
        {
            throw new NotFoundException("No active subscription found");
        }

        var newPlan = await _planRepository.GetByIdAsync(dto.PlanId);
        if (newPlan == null)
        {
            throw new NotFoundException("Plan not found");
        }

        subscription.ChangePlan(newPlan, dto.BillingCycle);
        await _subscriptionRepository.UpdateAsync(subscription);

        _logger.LogInformation("Plan changed for subscription: {SubscriptionId} to plan: {PlanName}", 
            subscription.Id, newPlan.Name);

        return MapToDto(subscription);
    }

    public async Task<SubscriptionDto> CancelSubscriptionAsync(Guid userId)
    {
        var subscription = await _subscriptionRepository.GetActiveByUserIdAsync(userId);
        if (subscription == null)
        {
            throw new NotFoundException("No active subscription found");
        }

        subscription.Cancel();
        await _subscriptionRepository.UpdateAsync(subscription);

        _logger.LogInformation("Subscription cancelled: {SubscriptionId} for user: {UserId}", 
            subscription.Id, userId);

        // Publish cancellation event for billing service
        var subscriptionCanceledEvent = new SubscriptionCanceledEvent
        {
            SubscriptionId = subscription.Id,
            UserId = userId,
            CanceledAt = subscription.CanceledAt.Value,
            EffectiveDate = subscription.EffectiveEndDate.Value
        };

        await _messagePublisher.PublishAsync(subscriptionCanceledEvent);
        _logger.LogInformation("Published SubscriptionCanceledEvent for subscription: {SubscriptionId}", subscription.Id);

        return MapToDto(subscription);
    }

    public async Task<SubscriptionDto> AddPaymentMethodAsync(Guid userId, AddPaymentMethodDto dto)
    {
        var subscription = await _subscriptionRepository.GetActiveByUserIdAsync(userId);
        if (subscription == null)
        {
            throw new NotFoundException("No active subscription found");
        }

        subscription.SetPaymentMethodStatus(true);
        await _subscriptionRepository.UpdateAsync(subscription);

        _logger.LogInformation("Payment method added for subscription: {SubscriptionId}", subscription.Id);

        // TODO: Publish event for billing service
        // await _messagePublisher.PublishAsync(new PaymentMethodAddedEvent { ... });

        return MapToDto(subscription);
    }

    public async Task ProcessTrialExpirationAsync()
    {
        var expiringTrials = await _subscriptionRepository.GetTrialExpiringTodayAsync();

        foreach (var subscription in expiringTrials)
        {
            if (subscription.HasPaymentMethod)
            {
                // Convert to paid subscription
                subscription.ActivateFromTrial();
                await _subscriptionRepository.UpdateAsync(subscription);
                
                _logger.LogInformation("Trial converted to paid subscription: {SubscriptionId}", subscription.Id);
                
                // Publish event to trigger automatic billing
                var statusChangedEvent = new SubscriptionStatusChangedEvent
                {
                    SubscriptionId = subscription.Id,
                    OldStatus = "Trial",
                    NewStatus = "Active",
                    Reason = "Trial expired - converted to paid subscription"
                };
                
                await _messagePublisher.PublishAsync(statusChangedEvent);
                _logger.LogInformation("Published trial-to-paid conversion event for: {SubscriptionId}", subscription.Id);
            }
            else
            {
                // Convert to free plan (if exists) or cancel
                subscription.ConvertTrialToFree();
                await _subscriptionRepository.UpdateAsync(subscription);
                
                _logger.LogInformation("Trial converted to free plan: {SubscriptionId}", subscription.Id);
                
                // Publish status change event
                var statusChangedEvent = new SubscriptionStatusChangedEvent
                {
                    SubscriptionId = subscription.Id,
                    OldStatus = "Trial",
                    NewStatus = "Active",
                    Reason = "Trial expired - converted to free plan"
                };
                
                await _messagePublisher.PublishAsync(statusChangedEvent);
            }
        }

        _logger.LogInformation("Processed {Count} trial expirations", expiringTrials.Count);
    }

    public async Task ProcessRecurringBillingAsync()
    {
        var subscriptionsForBilling = await _subscriptionRepository.GetSubscriptionsForBillingAsync(DateTime.UtcNow.Date);

        foreach (var subscription in subscriptionsForBilling)
        {
            // TODO: Trigger billing process via event or API call
            _logger.LogInformation("Processing billing for subscription: {SubscriptionId}", subscription.Id);
        }

        _logger.LogInformation("Processed billing for {Count} subscriptions", subscriptionsForBilling.Count);
    }

    private SubscriptionDto MapToDto(Subscription subscription)
    {
        return new SubscriptionDto
        {
            Id = subscription.Id,
            UserId = subscription.UserId,
            PlanId = subscription.PlanId,
            PlanName = subscription.Plan.Name,
            Status = subscription.Status.ToString(),
            BillingCycle = subscription.BillingCycle.ToString(),
            CurrentPrice = subscription.CurrentPrice,
            CreatedAt = subscription.CreatedAt,
            TrialStartAt = subscription.TrialStartAt,
            TrialEndAt = subscription.TrialEndAt,
            NextBillingDate = subscription.NextBillingDate,
            CanceledAt = subscription.CanceledAt,
            EffectiveEndDate = subscription.EffectiveEndDate,
            HasPaymentMethod = subscription.HasPaymentMethod,
            TrialDaysRemaining = subscription.GetTrialDaysRemaining(),
            IsTrialActive = subscription.IsTrialActive()
        };
    }
}
