using System.Globalization;
using StavSpendingTracker.Domain.Contracts;

namespace StavSpendingTracker.UI.Services;

/// <summary>Per-session cache of settings and categories, plus formatting helpers.</summary>
public class AppState(ApiClient api)
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public UserSettingsDto Settings { get; private set; } = new(1, "£");
    public List<CategoryDto> Categories { get; private set; } = [];
    public IEnumerable<CategoryDto> ActiveCategories => Categories.Where(c => !c.IsArchived);
    public bool Loaded { get; private set; }

    public event Action? Changed;

    public async Task EnsureLoadedAsync()
    {
        if (!Loaded)
            await ReloadAsync();
    }

    public async Task ReloadAsync()
    {
        // Categories first: that call also initialises a brand-new user's settings + defaults.
        Categories = await api.GetCategoriesAsync();
        Settings = await api.GetSettingsAsync();
        Loaded = true;
        Changed?.Invoke();
    }

    public void Reset()
    {
        Loaded = false;
        Categories = [];
    }

    public string Money(decimal amount) =>
        amount < 0 ? $"-{Settings.CurrencySymbol}{(-amount).ToString("N2", Inv)}" : $"{Settings.CurrencySymbol}{amount.ToString("N2", Inv)}";

    public static string Date(DateOnly d) => d.ToString("d MMM yyyy", Inv);
    public static string ShortDate(DateOnly d) => d.ToString("d MMM", Inv);

    public static string PeriodLabel(PayPeriodSummaryDto p) =>
        p.EndDate is { } end ? $"{Date(p.StartDate)} – {Date(end)}" : $"{Date(p.StartDate)} onwards";

    /// <summary>Month name for a period, based on the salary date - e.g. "November 2026".</summary>
    public static string PeriodName(PayPeriodSummaryDto p) => p.StartDate.ToString("MMMM yyyy", Inv);

    /// <summary>The configured pay day in a given month, clamped for short months.</summary>
    public DateOnly PayDateIn(int year, int month) =>
        new(year, month, Math.Min(Settings.PayDayOfMonth, DateTime.DaysInMonth(year, month)));

    /// <summary>Next expected pay date strictly after <paramref name="after"/>.</summary>
    public DateOnly NextPayDateAfter(DateOnly after)
    {
        var candidate = PayDateIn(after.Year, after.Month);
        if (candidate > after)
            return candidate;
        var next = after.AddMonths(1);
        return PayDateIn(next.Year, next.Month);
    }

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}
