namespace StavSpendingTracker.Domain.Entities;

/// <summary>
/// A pay period begins on the date a salary is logged and runs until the day
/// before the next logged salary (or is open-ended if it is the latest one).
/// </summary>
public class PayPeriod
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    /// <summary>The date the salary landed. Also the first day of the period.</summary>
    public DateOnly StartDate { get; set; }

    public decimal Salary { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
