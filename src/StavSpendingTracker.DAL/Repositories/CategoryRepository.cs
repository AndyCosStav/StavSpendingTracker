using Microsoft.EntityFrameworkCore;
using StavSpendingTracker.Domain.Entities;
using StavSpendingTracker.Domain.Repositories;

namespace StavSpendingTracker.DAL.Repositories;

internal class CategoryRepository(SpendingDbContext db) : ICategoryRepository
{
    public Task<List<Category>> GetAllAsync(string userId, CancellationToken ct = default) =>
        db.Categories.AsNoTracking().Where(c => c.UserId == userId).ToListAsync(ct);

    public Task<Category?> GetAsync(string userId, Guid id, CancellationToken ct = default) =>
        db.Categories.FirstOrDefaultAsync(c => c.UserId == userId && c.Id == id, ct);

    public Task<bool> NameExistsAsync(string userId, string name, Guid? excludingId, CancellationToken ct = default) =>
        db.Categories.AnyAsync(c => c.UserId == userId && c.Name.ToLower() == name.ToLower() && c.Id != excludingId, ct);

    public async Task AddRangeAsync(IEnumerable<Category> categories, CancellationToken ct = default)
    {
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Category category, CancellationToken ct = default)
    {
        db.Categories.Update(category);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Category category, CancellationToken ct = default)
    {
        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
    }
}
