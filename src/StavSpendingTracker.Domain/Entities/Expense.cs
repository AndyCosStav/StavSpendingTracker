namespace StavSpendingTracker.Domain.Entities;

public class Expense
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string? Notes { get; set; }

    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
