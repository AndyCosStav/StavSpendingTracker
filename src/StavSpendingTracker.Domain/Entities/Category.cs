namespace StavSpendingTracker.Domain.Entities;

/// <summary>A spending "genre" such as Groceries, Eating Out, Gym...</summary>
public class Category
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>Hex colour used in the UI, e.g. #4e79a7.</summary>
    public string Color { get; set; } = "#6c757d";

    /// <summary>Archived categories are hidden from pickers but kept for history.</summary>
    public bool IsArchived { get; set; }
}
