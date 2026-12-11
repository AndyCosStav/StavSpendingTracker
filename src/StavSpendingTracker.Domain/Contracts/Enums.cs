namespace StavSpendingTracker.Domain.Contracts;

public enum ExpenseSortBy
{
    Date,
    Amount,
    Title,
    Category,
}

public enum PeriodSortBy
{
    /// <summary>Most recent first (when descending).</summary>
    StartDate,
    TotalSpent,
    Remaining,
    Salary,
    /// <summary>Spend within a single category; requires a category id.</summary>
    CategorySpent,
}
