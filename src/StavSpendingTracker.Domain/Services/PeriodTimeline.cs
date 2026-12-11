using StavSpendingTracker.Domain.Entities;

namespace StavSpendingTracker.Domain.Services;

/// <summary>
/// Pure helper that works out period boundaries from an ordered list of pay periods.
/// A period covers [StartDate, next.StartDate).
/// </summary>
public sealed class PeriodTimeline
{
    private readonly List<PayPeriod> _ordered;

    public PeriodTimeline(IEnumerable<PayPeriod> periods) =>
        _ordered = periods.OrderBy(p => p.StartDate).ToList();

    public IReadOnlyList<PayPeriod> Periods => _ordered;

    public int IndexOf(Guid id) => _ordered.FindIndex(p => p.Id == id);

    public PayPeriod? Previous(int index) => index > 0 ? _ordered[index - 1] : null;

    public PayPeriod? Next(int index) => index >= 0 && index < _ordered.Count - 1 ? _ordered[index + 1] : null;

    /// <summary>Exclusive upper bound of the period, or null if open-ended.</summary>
    public DateOnly? EndExclusive(int index) => Next(index)?.StartDate;

    /// <summary>The period a given date falls into, or null if it is before the first salary.</summary>
    public PayPeriod? ForDate(DateOnly date) => _ordered.LastOrDefault(p => p.StartDate <= date);
}
