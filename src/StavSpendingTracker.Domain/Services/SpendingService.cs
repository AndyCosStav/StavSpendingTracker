using StavSpendingTracker.Domain.Contracts;
using StavSpendingTracker.Domain.Entities;
using StavSpendingTracker.Domain.Exceptions;
using StavSpendingTracker.Domain.Repositories;

namespace StavSpendingTracker.Domain.Services;

/// <summary>Pay periods (salary entries) and the expenses that fall inside them.</summary>
public class SpendingService(
    IPayPeriodRepository periods,
    IExpenseRepository expenses,
    ICategoryRepository categories,
    TimeProvider clock)
{
    // ---------- Pay periods ----------

    public async Task<PayPeriodSummaryDto?> GetCurrentAsync(string userId, CancellationToken ct = default)
    {
        var timeline = new PeriodTimeline(await periods.GetAllAsync(userId, ct));
        var current = timeline.ForDate(Today()) ?? timeline.Periods.LastOrDefault();
        return current is null ? null : await SummariseAsync(userId, timeline, current, ct);
    }

    public async Task<PayPeriodSummaryDto> GetAsync(string userId, Guid id, CancellationToken ct = default)
    {
        var timeline = new PeriodTimeline(await periods.GetAllAsync(userId, ct));
        var period = timeline.Periods.FirstOrDefault(p => p.Id == id) ?? throw new NotFoundException("Pay period not found.");
        return await SummariseAsync(userId, timeline, period, ct);
    }

    /// <summary>Every pay period, summarised, filtered and sorted for the history view.</summary>
    public async Task<List<PayPeriodSummaryDto>> GetHistoryAsync(string userId, PeriodHistoryQuery query, CancellationToken ct = default)
    {
        var timeline = new PeriodTimeline(await periods.GetAllAsync(userId, ct));
        if (timeline.Periods.Count == 0)
            return [];

        // One query for all expenses, then bucket them in memory - fine for personal-scale data.
        var allExpenses = await expenses.GetInRangeAsync(userId, timeline.Periods[0].StartDate, null, ct);

        var summaries = timeline.Periods
            .Select((p, i) => Summarise(timeline, i, ExpensesFor(allExpenses, p.StartDate, timeline.EndExclusive(i)), Today()))
            .Where(s => query.Year is null || s.StartDate.Year == query.Year)
            .ToList();

        if (query.SortBy == PeriodSortBy.CategorySpent && query.CategoryId is null)
            throw new DomainValidationException("Choose a category to sort by category spend.");

        decimal CategorySpend(PayPeriodSummaryDto s) =>
            s.Categories.FirstOrDefault(c => c.CategoryId == query.CategoryId)?.Total ?? 0m;

        IEnumerable<PayPeriodSummaryDto> filtered = summaries;
        if (query.CategoryId is not null)
            filtered = filtered.Where(s => CategorySpend(s) > 0);

        Func<PayPeriodSummaryDto, object> key = query.SortBy switch
        {
            PeriodSortBy.TotalSpent => s => s.TotalSpent,
            PeriodSortBy.Remaining => s => s.Remaining,
            PeriodSortBy.Salary => s => s.Salary,
            PeriodSortBy.CategorySpent => s => CategorySpend(s),
            _ => s => s.StartDate,
        };

        return (query.Descending ? filtered.OrderByDescending(key) : filtered.OrderBy(key)).ToList();
    }

    public async Task<PayPeriodSummaryDto> CreatePeriodAsync(string userId, SavePayPeriodRequest request, CancellationToken ct = default)
    {
        await ValidatePeriodAsync(userId, request, null, ct);
        var period = new PayPeriod
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            StartDate = request.StartDate,
            Salary = Math.Round(request.Salary, 2),
            Notes = Clean(request.Notes),
            CreatedAt = clock.GetUtcNow(),
        };
        await periods.AddAsync(period, ct);
        return await GetAsync(userId, period.Id, ct);
    }

    public async Task<PayPeriodSummaryDto> UpdatePeriodAsync(string userId, Guid id, SavePayPeriodRequest request, CancellationToken ct = default)
    {
        var period = await periods.GetAsync(userId, id, ct) ?? throw new NotFoundException("Pay period not found.");
        await ValidatePeriodAsync(userId, request, id, ct);
        period.StartDate = request.StartDate;
        period.Salary = Math.Round(request.Salary, 2);
        period.Notes = Clean(request.Notes);
        await periods.UpdateAsync(period, ct);
        return await GetAsync(userId, id, ct);
    }

    /// <summary>
    /// Deletes a salary entry. Its expenses roll into the previous period; if it's the first period
    /// and still has expenses, deletion is refused so nothing is orphaned.
    /// </summary>
    public async Task DeletePeriodAsync(string userId, Guid id, CancellationToken ct = default)
    {
        var timeline = new PeriodTimeline(await periods.GetAllAsync(userId, ct));
        var index = timeline.IndexOf(id);
        if (index < 0)
            throw new NotFoundException("Pay period not found.");

        var period = timeline.Periods[index];
        if (index == 0 && await expenses.CountInRangeAsync(userId, period.StartDate, timeline.EndExclusive(index), ct) > 0)
            throw new DomainValidationException("This is your earliest pay period and it still has expenses. Delete those first.");

        await periods.DeleteAsync(period, ct);
    }

    // ---------- Expenses ----------

    public async Task<List<ExpenseDto>> GetExpensesAsync(string userId, Guid periodId, ExpenseQuery query, CancellationToken ct = default)
    {
        var timeline = new PeriodTimeline(await periods.GetAllAsync(userId, ct));
        var index = timeline.IndexOf(periodId);
        if (index < 0)
            throw new NotFoundException("Pay period not found.");

        var items = await expenses.GetInRangeAsync(userId, timeline.Periods[index].StartDate, timeline.EndExclusive(index), ct);
        return ApplyQuery(items, query).Select(ToDto).ToList();
    }

    public async Task<ExpenseDto> AddExpenseAsync(string userId, SaveExpenseRequest request, CancellationToken ct = default)
    {
        await ValidateExpenseAsync(userId, request, ct);
        var expense = new Expense
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = request.Title.Trim(),
            Amount = Math.Round(request.Amount, 2),
            Date = request.Date,
            CategoryId = request.CategoryId,
            Notes = Clean(request.Notes),
            CreatedAt = clock.GetUtcNow(),
        };
        await expenses.AddAsync(expense, ct);
        return ToDto((await expenses.GetAsync(userId, expense.Id, ct))!);
    }

    public async Task<ExpenseDto> UpdateExpenseAsync(string userId, Guid id, SaveExpenseRequest request, CancellationToken ct = default)
    {
        var expense = await expenses.GetAsync(userId, id, ct) ?? throw new NotFoundException("Expense not found.");
        await ValidateExpenseAsync(userId, request, ct);
        expense.Title = request.Title.Trim();
        expense.Amount = Math.Round(request.Amount, 2);
        expense.Date = request.Date;
        expense.CategoryId = request.CategoryId;
        expense.Notes = Clean(request.Notes);
        await expenses.UpdateAsync(expense, ct);
        return ToDto((await expenses.GetAsync(userId, id, ct))!);
    }

    public async Task DeleteExpenseAsync(string userId, Guid id, CancellationToken ct = default)
    {
        var expense = await expenses.GetAsync(userId, id, ct) ?? throw new NotFoundException("Expense not found.");
        await expenses.DeleteAsync(expense, ct);
    }

    // ---------- Helpers ----------

    internal static IEnumerable<Expense> ApplyQuery(IEnumerable<Expense> items, ExpenseQuery q)
    {
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            items = items.Where(e => e.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                                     || (e.Notes?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        if (q.CategoryIds is { Count: > 0 })
            items = items.Where(e => q.CategoryIds.Contains(e.CategoryId));
        if (q.MinAmount is not null)
            items = items.Where(e => e.Amount >= q.MinAmount);
        if (q.MaxAmount is not null)
            items = items.Where(e => e.Amount <= q.MaxAmount);

        Func<Expense, object> key = q.SortBy switch
        {
            ExpenseSortBy.Amount => e => e.Amount,
            ExpenseSortBy.Title => e => e.Title.ToLowerInvariant(),
            ExpenseSortBy.Category => e => e.Category?.Name ?? string.Empty,
            _ => e => e.Date,
        };

        var sorted = q.Descending ? items.OrderByDescending(key) : items.OrderBy(key);
        return sorted.ThenByDescending(e => e.CreatedAt);
    }

    private async Task<PayPeriodSummaryDto> SummariseAsync(string userId, PeriodTimeline timeline, PayPeriod period, CancellationToken ct)
    {
        var index = timeline.IndexOf(period.Id);
        var items = await expenses.GetInRangeAsync(userId, period.StartDate, timeline.EndExclusive(index), ct);
        return Summarise(timeline, index, items, Today());
    }

    internal static PayPeriodSummaryDto Summarise(PeriodTimeline timeline, int index, IReadOnlyCollection<Expense> items, DateOnly today)
    {
        var period = timeline.Periods[index];
        var total = items.Sum(e => e.Amount);
        var breakdown = items
            .GroupBy(e => e.CategoryId)
            .Select(g =>
            {
                var cat = g.First().Category;
                var sum = g.Sum(e => e.Amount);
                return new CategoryBreakdownDto(
                    g.Key,
                    cat?.Name ?? "Unknown",
                    cat?.Color ?? "#6c757d",
                    sum,
                    g.Count(),
                    total == 0 ? 0 : (double)(sum / total * 100m));
            })
            .OrderByDescending(c => c.Total)
            .ToList();

        var endExclusive = timeline.EndExclusive(index);
        return new PayPeriodSummaryDto(
            period.Id,
            period.StartDate,
            endExclusive?.AddDays(-1),
            period.Salary,
            total,
            period.Salary - total,
            items.Count,
            period.Notes,
            breakdown,
            timeline.Previous(index)?.Id,
            timeline.Next(index)?.Id,
            today >= period.StartDate && (endExclusive is null || today < endExclusive));
    }

    private static List<Expense> ExpensesFor(IEnumerable<Expense> all, DateOnly from, DateOnly? toExclusive) =>
        all.Where(e => e.Date >= from && (toExclusive is null || e.Date < toExclusive)).ToList();

    private async Task ValidatePeriodAsync(string userId, SavePayPeriodRequest request, Guid? id, CancellationToken ct)
    {
        if (request.Salary <= 0)
            throw new DomainValidationException("Salary must be greater than zero.");
        if (request.StartDate == default)
            throw new DomainValidationException("Choose the date your salary was paid.");
        if (await periods.ExistsOnDateAsync(userId, request.StartDate, id, ct))
            throw new DomainValidationException($"You already logged a salary on {request.StartDate:dd MMM yyyy}.");
    }

    private async Task ValidateExpenseAsync(string userId, SaveExpenseRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 100)
            throw new DomainValidationException("Title must be between 1 and 100 characters.");
        if (request.Amount <= 0)
            throw new DomainValidationException("Amount must be greater than zero.");

        var category = await categories.GetAsync(userId, request.CategoryId, ct);
        if (category is null)
            throw new DomainValidationException("Choose a valid category.");

        var timeline = new PeriodTimeline(await periods.GetAllAsync(userId, ct));
        if (timeline.ForDate(request.Date) is null)
            throw new DomainValidationException("That date is before your first logged salary. Log a salary first.");
    }

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static ExpenseDto ToDto(Expense e) => new(
        e.Id, e.Title, e.Amount, e.Date, e.Notes, e.CategoryId,
        e.Category?.Name ?? "Unknown", e.Category?.Color ?? "#6c757d");
}
