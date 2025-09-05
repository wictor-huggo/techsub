using TechSub.Subscriptions.Api.Application.DTOs;
using TechSub.Subscriptions.Api.Domain.Entities;
using TechSub.Shared.DTOs;

namespace TechSub.Subscriptions.Api.Application.Interfaces;

public interface IPlanService
{
    Task<List<PlanDto>> GetActivePlansAsync();
    Task<PlanDto?> GetPlanByIdAsync(Guid planId);
    Task<PlanDto> CreatePlanAsync(CreatePlanDto dto);
}

public interface ISubscriptionService
{
    Task<SubscriptionDto> CreateSubscriptionAsync(Guid userId, CreateSubscriptionDto dto);
    Task<SubscriptionDto?> GetUserActiveSubscriptionAsync(Guid userId);
    Task<List<SubscriptionDto>> GetUserSubscriptionsAsync(Guid userId);
    Task<SubscriptionDto> ChangePlanAsync(Guid userId, ChangePlanDto dto);
    Task<SubscriptionDto> CancelSubscriptionAsync(Guid userId);
    Task<SubscriptionDto> AddPaymentMethodAsync(Guid userId, AddPaymentMethodDto dto);
    Task ProcessTrialExpirationAsync();
    Task ProcessRecurringBillingAsync();
}

public interface IReportService  
{
    Task<MrrReportDto> GetMrrReportAsync();
    Task<SubscriptionReportDto> GetSubscriptionReportAsync();
}

// Repository Interfaces
public interface IPlanRepository
{
    Task<List<Plan>> GetActivePlansAsync();
    Task<Plan?> GetByIdAsync(Guid planId);
    Task<Plan> AddAsync(Plan plan);
    Task UpdateAsync(Plan plan);
}

public interface ISubscriptionRepository
{
    Task<Subscription?> GetActiveByUserIdAsync(Guid userId);
    Task<List<Subscription>> GetByUserIdAsync(Guid userId);
    Task<Subscription?> GetByIdAsync(Guid subscriptionId);
    Task<Subscription> AddAsync(Subscription subscription);
    Task UpdateAsync(Subscription subscription);
    Task<List<Subscription>> GetActiveSubscriptionsAsync();
    Task<List<Subscription>> GetTrialExpiringTodayAsync();
    Task<List<Subscription>> GetSubscriptionsForBillingAsync(DateTime date);
    Task<decimal> GetMrrAsync();
    Task<List<PlanMrrDto>> GetMrrBreakdownByPlanAsync();
    Task<SubscriptionReportDto> GetSubscriptionReportAsync();
}
