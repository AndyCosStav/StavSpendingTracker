using Microsoft.EntityFrameworkCore;
using StavSpendingTracker.Domain.Entities;
using StavSpendingTracker.Domain.Repositories;

namespace StavSpendingTracker.DAL.Repositories;

internal class PayPeriodRepository(SpendingDbContext db) : IPayPeriodRepository
{
    public Task<List<PayPeriod>> GetAllAsync(string userId, CancellationToken ct = default) =>
        db.PayPeriods.AsNoTracking().Where(p => p.UserId == userId).OrderBy(p => p.StartDate).ToListAsync(ct);

    public Task<PayPeriod?> GetAsync(string userId, Guid id, CancellationToken ct = default) =>
        db.PayPeriods.FirstOrDefaultAsync(p => p.UserId == userId && p.Id == id, ct);

    public Task<bool> ExistsOnDateAsync(string userId, DateOnly startDate, Guid? excludingId, CancellationToken ct = default) =>
        db.PayPeriods.AnyAsync(p => p.UserId == userId && p.StartDate == startDate && p.Id != excludingId, ct);

    public async Task AddAsync(PayPeriod period, CancellationToken ct = default)
    {
        db.PayPeriods.Add(period);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(PayPeriod period, CancellationToken ct = default)
    {
        db.PayPeriods.Update(period);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(PayPeriod period, CancellationToken ct = default)
    {
        db.PayPeriods.Remove(period);
        await db.SaveChangesAsync(ct);
    }
}
