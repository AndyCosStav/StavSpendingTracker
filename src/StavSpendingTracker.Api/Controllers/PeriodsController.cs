using Microsoft.AspNetCore.Mvc;
using StavSpendingTracker.Domain.Contracts;
using StavSpendingTracker.Domain.Services;

namespace StavSpendingTracker.Api.Controllers;

/// <summary>Pay periods: one per logged salary, plus the expenses that fall inside each.</summary>
[Route("api/periods")]
public class PeriodsController(SpendingService spending) : ApiControllerBase
{
    /// <summary>History of all pay periods, filtered and sorted.</summary>
    [HttpGet]
    public Task<List<PayPeriodSummaryDto>> GetHistory(
        [FromQuery] PeriodSortBy sortBy = PeriodSortBy.StartDate,
        [FromQuery] bool descending = true,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] int? year = null,
        CancellationToken ct = default) =>
        spending.GetHistoryAsync(UserId, new PeriodHistoryQuery(sortBy, descending, categoryId, year), ct);

    /// <summary>The period containing today, or 204 if no salary has been logged yet.</summary>
    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent(CancellationToken ct) =>
        await spending.GetCurrentAsync(UserId, ct) is { } current ? Ok(current) : NoContent();

    [HttpGet("{id:guid}")]
    public Task<PayPeriodSummaryDto> Get(Guid id, CancellationToken ct) => spending.GetAsync(UserId, id, ct);

    [HttpPost]
    public Task<PayPeriodSummaryDto> Create(SavePayPeriodRequest request, CancellationToken ct) =>
        spending.CreatePeriodAsync(UserId, request, ct);

    [HttpPut("{id:guid}")]
    public Task<PayPeriodSummaryDto> Update(Guid id, SavePayPeriodRequest request, CancellationToken ct) =>
        spending.UpdatePeriodAsync(UserId, id, request, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await spending.DeletePeriodAsync(UserId, id, ct);
        return NoContent();
    }

    /// <summary>Expenses in a period, with optional search / category / amount filters.</summary>
    [HttpGet("{id:guid}/expenses")]
    public Task<List<ExpenseDto>> GetExpenses(
        Guid id,
        [FromQuery] string? search = null,
        [FromQuery] Guid[]? categoryIds = null,
        [FromQuery] decimal? minAmount = null,
        [FromQuery] decimal? maxAmount = null,
        [FromQuery] ExpenseSortBy sortBy = ExpenseSortBy.Date,
        [FromQuery] bool descending = true,
        CancellationToken ct = default) =>
        spending.GetExpensesAsync(UserId, id,
            new ExpenseQuery(search, categoryIds, minAmount, maxAmount, sortBy, descending), ct);
}
