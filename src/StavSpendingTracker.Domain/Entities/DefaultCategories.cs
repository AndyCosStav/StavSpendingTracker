namespace StavSpendingTracker.Domain.Entities;

public static class DefaultCategories
{
    public static readonly IReadOnlyList<(string Name, string Color)> All =
    [
        ("Groceries", "#59a14f"),
        ("Eating Out", "#f28e2b"),
        ("Friends", "#b07aa1"),
        ("Gym", "#4e79a7"),
        ("Bills", "#e15759"),
        ("Transport", "#76b7b2"),
        ("Shopping", "#edc948"),
        ("Entertainment", "#ff9da7"),
        ("Other", "#9c755f"),
    ];
}
