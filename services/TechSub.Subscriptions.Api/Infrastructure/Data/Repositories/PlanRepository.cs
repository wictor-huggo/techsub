using Microsoft.EntityFrameworkCore;
using TechSub.Subscriptions.Api.Application.Interfaces;
using TechSub.Subscriptions.Api.Domain.Entities;

namespace TechSub.Subscriptions.Api.Infrastructure.Data.Repositories;

public class PlanRepository : IPlanRepository
{
    private readonly SubscriptionsDbContext _context;

    public PlanRepository(SubscriptionsDbContext context)
    {
        _context = context;
    }

    public async Task<List<Plan>> GetActivePlansAsync()
    {
        return await _context.Plans
            .Where(p => p.IsActive)
            .OrderBy(p => p.MonthlyPrice)
            .ToListAsync();
    }

    public async Task<Plan?> GetByIdAsync(Guid planId)
    {
        return await _context.Plans.FirstOrDefaultAsync(p => p.Id == planId);
    }

    public async Task<Plan> AddAsync(Plan plan)
    {
        _context.Plans.Add(plan);
        await _context.SaveChangesAsync();
        return plan;
    }

    public async Task UpdateAsync(Plan plan)
    {
        _context.Plans.Update(plan);
        await _context.SaveChangesAsync();
    }
}
