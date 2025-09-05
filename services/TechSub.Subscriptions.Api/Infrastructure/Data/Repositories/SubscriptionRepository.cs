using Microsoft.EntityFrameworkCore;
using TechSub.Subscriptions.Api.Application.DTOs;
using TechSub.Subscriptions.Api.Application.Interfaces;
using TechSub.Subscriptions.Api.Domain.Entities;
using TechSub.Shared.Domain;

namespace TechSub.Subscriptions.Api.Infrastructure.Data.Repositories;

public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly SubscriptionsDbContext _context;

    public SubscriptionRepository(SubscriptionsDbContext context)
    {
        _context = context;
    }

    public async Task<Subscription?> GetActiveByUserIdAsync(Guid userId)
    {
        return await _context.Subscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.UserId == userId && 
                                    (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trial));
    }

    public async Task<List<Subscription>> GetByUserIdAsync(Guid userId)
    {
        return await _context.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();
    }

    public async Task<Subscription?> GetByIdAsync(Guid subscriptionId)
    {
        return await _context.Subscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId);
    }

    public async Task<Subscription> AddAsync(Subscription subscription)
    {
        _context.Subscriptions.Add(subscription);
        await _context.SaveChangesAsync();
        return subscription;
    }

    public async Task UpdateAsync(Subscription subscription)
    {
        _context.Subscriptions.Update(subscription);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Subscription>> GetActiveSubscriptionsAsync()
    {
        return await _context.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trial)
            .ToListAsync();
    }

    public async Task<List<Subscription>> GetTrialExpiringTodayAsync()
    {
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        return await _context.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.Status == SubscriptionStatus.Trial &&
                       s.TrialEndAt.HasValue &&
                       s.TrialEndAt.Value >= today &&
                       s.TrialEndAt.Value < tomorrow)
            .ToListAsync();
    }

    public async Task<List<Subscription>> GetSubscriptionsForBillingAsync(DateTime date)
    {
        return await _context.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.Status == SubscriptionStatus.Active &&
                       s.NextBillingDate.HasValue &&
                       s.NextBillingDate.Value.Date == date.Date)
            .ToListAsync();
    }

    public async Task<decimal> GetMrrAsync()
    {
        // MRR = Sum of all active monthly subscriptions + (annual subscriptions / 12)
        var monthlyMrr = await _context.Subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active && s.BillingCycle == BillingCycle.Monthly)
            .SumAsync(s => s.CurrentPrice);

        var annualMrr = await _context.Subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active && s.BillingCycle == BillingCycle.Annual)
            .SumAsync(s => s.CurrentPrice / 12);

        return monthlyMrr + annualMrr;
    }

    public async Task<List<PlanMrrDto>> GetMrrBreakdownByPlanAsync()
    {
        var result = await _context.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.Status == SubscriptionStatus.Active)
            .GroupBy(s => new { s.PlanId, s.Plan.Name })
            .Select(g => new PlanMrrDto
            {
                PlanId = g.Key.PlanId,
                PlanName = g.Key.Name,
                Mrr = g.Where(s => s.BillingCycle == BillingCycle.Monthly).Sum(s => s.CurrentPrice) +
                      g.Where(s => s.BillingCycle == BillingCycle.Annual).Sum(s => s.CurrentPrice / 12),
                ActiveSubscriptions = g.Count()
            })
            .ToListAsync();

        return result;
    }

    public async Task<SubscriptionReportDto> GetSubscriptionReportAsync()
    {
        var activeByPlan = await _context.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trial)
            .GroupBy(s => new { s.PlanId, s.Plan.Name })
            .Select(g => new PlanSubscriptionCountDto
            {
                PlanId = g.Key.PlanId,
                PlanName = g.Key.Name,
                ActiveCount = g.Count(s => s.Status == SubscriptionStatus.Active),
                TrialCount = g.Count(s => s.Status == SubscriptionStatus.Trial)
            })
            .ToListAsync();

        var totalActive = activeByPlan.Sum(p => p.ActiveCount);
        var totalTrial = activeByPlan.Sum(p => p.TrialCount);

        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var cancelledThisMonth = await _context.Subscriptions
            .CountAsync(s => s.CanceledAt.HasValue && s.CanceledAt.Value >= startOfMonth);

        return new SubscriptionReportDto
        {
            ActiveByPlan = activeByPlan,
            TotalActiveSubscriptions = totalActive,
            TotalTrialSubscriptions = totalTrial,
            TotalCancelledThisMonth = cancelledThisMonth,
            GeneratedAt = DateTime.UtcNow
        };
    }
}
