using Microsoft.EntityFrameworkCore;
using StavSpendingTracker.Domain.Entities;
using StavSpendingTracker.Domain.Repositories;

namespace StavSpendingTracker.DAL.Repositories;

internal class UserSettingsRepository(SpendingDbContext db) : IUserSettingsRepository
{
    public Task<UserSettings?> GetAsync(string userId, CancellationToken ct = default) =>
        db.UserSettings.FirstOrDefaultAsync(s => s.UserId == userId, ct);

    public async Task AddAsync(UserSettings settings, CancellationToken ct = default)
    {
        db.UserSettings.Add(settings);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(UserSettings settings, CancellationToken ct = default)
    {
        db.UserSettings.Update(settings);
        await db.SaveChangesAsync(ct);
    }
}
