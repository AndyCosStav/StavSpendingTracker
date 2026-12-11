using StavSpendingTracker.Domain.Entities;

namespace StavSpendingTracker.Domain.Repositories;

public interface IPayPeriodRepository
{
    /// <summary>All of a user's pay periods ordered by start date ascending.</summary>
    Task<List<PayPeriod>> GetAllAsync(string userId, CancellationToken ct = default);
    Task<PayPeriod?> GetAsync(string userId, Guid id, CancellationToken ct = default);
    Task<bool> ExistsOnDateAsync(string userId, DateOnly startDate, Guid? excludingId, CancellationToken ct = default);
    Task AddAsync(PayPeriod period, CancellationToken ct = default);
    Task UpdateAsync(PayPeriod period, CancellationToken ct = default);
    Task DeleteAsync(PayPeriod period, CancellationToken ct = default);
}

public interface IExpenseRepository
{
    /// <summary>Expenses (with category) whose date is in [from, toExclusive). A null upper bound is open-ended.</summary>
    Task<List<Expense>> GetInRangeAsync(string userId, DateOnly from, DateOnly? toExclusive, CancellationToken ct = default);
    Task<Expense?> GetAsync(string userId, Guid id, CancellationToken ct = default);
    Task<bool> AnyForCategoryAsync(string userId, Guid categoryId, CancellationToken ct = default);
    Task<int> CountInRangeAsync(string userId, DateOnly from, DateOnly? toExclusive, CancellationToken ct = default);
    Task AddAsync(Expense expense, CancellationToken ct = default);
    Task UpdateAsync(Expense expense, CancellationToken ct = default);
    Task DeleteAsync(Expense expense, CancellationToken ct = default);
}

public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync(string userId, CancellationToken ct = default);
    Task<Category?> GetAsync(string userId, Guid id, CancellationToken ct = default);
    Task<bool> NameExistsAsync(string userId, string name, Guid? excludingId, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<Category> categories, CancellationToken ct = default);
    Task UpdateAsync(Category category, CancellationToken ct = default);
    Task DeleteAsync(Category category, CancellationToken ct = default);
}

public interface IUserSettingsRepository
{
    Task<UserSettings?> GetAsync(string userId, CancellationToken ct = default);
    Task AddAsync(UserSettings settings, CancellationToken ct = default);
    Task UpdateAsync(UserSettings settings, CancellationToken ct = default);
}
