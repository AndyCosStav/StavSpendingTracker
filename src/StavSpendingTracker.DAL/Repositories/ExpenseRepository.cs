using Microsoft.EntityFrameworkCore;
using StavSpendingTracker.Domain.Entities;
using StavSpendingTracker.Domain.Repositories;

namespace StavSpendingTracker.DAL.Repositories;

internal class ExpenseRepository(SpendingDbContext db) : IExpenseRepository
{
    public Task<List<Expense>> GetInRangeAsync(string userId, DateOnly from, DateOnly? toExclusive, CancellationToken ct = default) =>
        InRange(userId, from, toExclusive).Include(e => e.Category).AsNoTracking().ToListAsync(ct);

    public Task<int> CountInRangeAsync(string userId, DateOnly from, DateOnly? toExclusive, CancellationToken ct = default) =>
        InRange(userId, from, toExclusive).CountAsync(ct);

    public Task<Expense?> GetAsync(string userId, Guid id, CancellationToken ct = default) =>
        db.Expenses.Include(e => e.Category).AsNoTracking().FirstOrDefaultAsync(e => e.UserId == userId && e.Id == id, ct);

    public Task<bool> AnyForCategoryAsync(string userId, Guid categoryId, CancellationToken ct = default) =>
        db.Expenses.AnyAsync(e => e.UserId == userId && e.CategoryId == categoryId, ct);

    public async Task AddAsync(Expense expense, CancellationToken ct = default)
    {
        db.Expenses.Add(expense);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Expense expense, CancellationToken ct = default)
    {
        // Entities come back untracked; drop the (possibly stale) navigation so only the FK is written.
        expense.Category = null;
        db.Expenses.Update(expense);
        await db.SaveChangesAsync(ct);
        db.Entry(expense).State = EntityState.Detached;
    }

    public async Task DeleteAsync(Expense expense, CancellationToken ct = default)
    {
        expense.Category = null;
        db.Expenses.Remove(expense);
        await db.SaveChangesAsync(ct);
    }

    private IQueryable<Expense> InRange(string userId, DateOnly from, DateOnly? toExclusive)
    {
        var q = db.Expenses.Where(e => e.UserId == userId && e.Date >= from);
        return toExclusive is null ? q : q.Where(e => e.Date < toExclusive);
    }
}
