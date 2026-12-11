namespace StavSpendingTracker.Domain.Entities;

public class UserSettings
{
    public string UserId { get; set; } = string.Empty;

    /// <summary>Day of the month the user normally gets paid (1-31). Used to pre-fill the salary date.</summary>
    public int PayDayOfMonth { get; set; } = 1;

    public string CurrencySymbol { get; set; } = "£";
}
