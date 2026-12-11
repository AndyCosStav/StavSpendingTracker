namespace StavSpendingTracker.Domain.Contracts;

// ---- Categories ----
public record CategoryDto(Guid Id, string Name, string Color, bool IsArchived);

public record SaveCategoryRequest(string Name, string Color, bool IsArchived = false);

// ---- Settings ----
public record UserSettingsDto(int PayDayOfMonth, string CurrencySymbol);

// ---- Pay periods ----
public record SavePayPeriodRequest(DateOnly StartDate, decimal Salary, string? Notes);

public record CategoryBreakdownDto(
    Guid CategoryId,
    string Name,
    string Color,
    decimal Total,
    int Count,
    double PercentOfSpent);

public record PayPeriodSummaryDto(
    Guid Id,
    DateOnly StartDate,
    // Inclusive last day of the period; null when this is the latest (open) period.
    DateOnly? EndDate,
    decimal Salary,
    decimal TotalSpent,
    decimal Remaining,
    int ExpenseCount,
    string? Notes,
    IReadOnlyList<CategoryBreakdownDto> Categories,
    Guid? PreviousPeriodId,
    Guid? NextPeriodId,
    // True when today falls inside this period.
    bool IsCurrent)
{
    public double PercentSpent => Salary <= 0 ? 0 : (double)(TotalSpent / Salary * 100m);
}

public record PeriodHistoryQuery(
    PeriodSortBy SortBy = PeriodSortBy.StartDate,
    bool Descending = true,
    Guid? CategoryId = null,
    int? Year = null);

// ---- Expenses ----
public record ExpenseDto(
    Guid Id,
    string Title,
    decimal Amount,
    DateOnly Date,
    string? Notes,
    Guid CategoryId,
    string CategoryName,
    string CategoryColor);

public record SaveExpenseRequest(string Title, decimal Amount, DateOnly Date, Guid CategoryId, string? Notes);

public record ExpenseQuery(
    string? Search = null,
    IReadOnlyList<Guid>? CategoryIds = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    ExpenseSortBy SortBy = ExpenseSortBy.Date,
    bool Descending = true);
