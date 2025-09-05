using TechSub.Subscriptions.Api.Application.DTOs;
using TechSub.Subscriptions.Api.Application.Interfaces;
using TechSub.Subscriptions.Api.Domain.Entities;
using TechSub.Shared.Exceptions;

namespace TechSub.Subscriptions.Api.Application.Services;

public class PlanService : IPlanService
{
    private readonly IPlanRepository _planRepository;
    private readonly ILogger<PlanService> _logger;

    public PlanService(IPlanRepository planRepository, ILogger<PlanService> logger)
    {
        _planRepository = planRepository;
        _logger = logger;
    }

    public async Task<List<PlanDto>> GetActivePlansAsync()
    {
        var plans = await _planRepository.GetActivePlansAsync();
        
        return plans.Select(p => new PlanDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            MonthlyPrice = p.MonthlyPrice,
            AnnualPrice = p.AnnualPrice,
            IsTrialEligible = p.IsTrialEligible,
            TrialDays = p.TrialDays,
            IsActive = p.IsActive
        }).ToList();
    }

    public async Task<PlanDto?> GetPlanByIdAsync(Guid planId)
    {
        var plan = await _planRepository.GetByIdAsync(planId);
        if (plan == null) return null;

        return new PlanDto
        {
            Id = plan.Id,
            Name = plan.Name,
            Description = plan.Description,
            MonthlyPrice = plan.MonthlyPrice,
            AnnualPrice = plan.AnnualPrice,
            IsTrialEligible = plan.IsTrialEligible,
            TrialDays = plan.TrialDays,
            IsActive = plan.IsActive
        };
    }

    public async Task<PlanDto> CreatePlanAsync(CreatePlanDto dto)
    {
        var plan = new Plan(dto.Name, dto.Description, dto.MonthlyPrice, dto.AnnualPrice, 
                           dto.IsTrialEligible, dto.TrialDays);

        await _planRepository.AddAsync(plan);

        _logger.LogInformation("Plan created: {PlanId} - {PlanName}", plan.Id, plan.Name);

        return new PlanDto
        {
            Id = plan.Id,
            Name = plan.Name,
            Description = plan.Description,
            MonthlyPrice = plan.MonthlyPrice,
            AnnualPrice = plan.AnnualPrice,
            IsTrialEligible = plan.IsTrialEligible,
            TrialDays = plan.TrialDays,
            IsActive = plan.IsActive
        };
    }
}
