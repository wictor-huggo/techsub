using TechSub.Subscriptions.Api.Application.DTOs;
using TechSub.Subscriptions.Api.Application.Interfaces;

namespace TechSub.Subscriptions.Api.Application.Services;

public class ReportService : IReportService
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ILogger<ReportService> _logger;

    public ReportService(ISubscriptionRepository subscriptionRepository, ILogger<ReportService> logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _logger = logger;
    }

    public async Task<MrrReportDto> GetMrrReportAsync()
    {
        var totalMrr = await _subscriptionRepository.GetMrrAsync();
        var breakdown = await _subscriptionRepository.GetMrrBreakdownByPlanAsync();
        var activeSubscriptions = await _subscriptionRepository.GetActiveSubscriptionsAsync();

        var trialCount = activeSubscriptions.Count(s => s.Status == Shared.Domain.SubscriptionStatus.Trial);
        var activeCount = activeSubscriptions.Count(s => s.Status == Shared.Domain.SubscriptionStatus.Active);

        _logger.LogInformation("MRR report generated: Total MRR: {MRR}, Active: {Active}, Trial: {Trial}", 
            totalMrr, activeCount, trialCount);

        return new MrrReportDto
        {
            TotalMrr = totalMrr,
            Growth = 0, // TODO: Calculate growth based on historical data
            ActiveSubscriptions = activeCount,
            TrialSubscriptions = trialCount,
            Currency = "BRL",
            CalculatedAt = DateTime.UtcNow,
            BreakdownByPlan = breakdown
        };
    }

    public async Task<SubscriptionReportDto> GetSubscriptionReportAsync()
    {
        var report = await _subscriptionRepository.GetSubscriptionReportAsync();
        
        _logger.LogInformation("Subscription report generated: Total Active: {Active}, Total Trial: {Trial}", 
            report.TotalActiveSubscriptions, report.TotalTrialSubscriptions);

        return report;
    }
}
