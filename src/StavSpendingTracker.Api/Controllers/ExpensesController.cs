using Microsoft.AspNetCore.Mvc;
using StavSpendingTracker.Domain.Contracts;
using StavSpendingTracker.Domain.Services;

namespace StavSpendingTracker.Api.Controllers;

[Route("api/expenses")]
public class ExpensesController(SpendingService spending) : ApiControllerBase
{
    [HttpPost]
    public Task<ExpenseDto> Create(SaveExpenseRequest request, CancellationToken ct) =>
        spending.AddExpenseAsync(UserId, request, ct);

    [HttpPut("{id:guid}")]
    public Task<ExpenseDto> Update(Guid id, SaveExpenseRequest request, CancellationToken ct) =>
        spending.UpdateExpenseAsync(UserId, id, request, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await spending.DeleteExpenseAsync(UserId, id, ct);
        return NoContent();
    }
}
