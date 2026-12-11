using Microsoft.AspNetCore.Mvc;
using StavSpendingTracker.Domain.Contracts;
using StavSpendingTracker.Domain.Services;

namespace StavSpendingTracker.Api.Controllers;

[Route("api/categories")]
public class CategoriesController(CategoryService categories) : ApiControllerBase
{
    [HttpGet]
    public Task<List<CategoryDto>> GetAll(CancellationToken ct) => categories.GetAllAsync(UserId, ct);

    [HttpPost]
    public Task<CategoryDto> Create(SaveCategoryRequest request, CancellationToken ct) =>
        categories.CreateAsync(UserId, request, ct);

    [HttpPut("{id:guid}")]
    public Task<CategoryDto> Update(Guid id, SaveCategoryRequest request, CancellationToken ct) =>
        categories.UpdateAsync(UserId, id, request, ct);

    /// <summary>Deletes the category, or archives it if expenses still use it.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await categories.DeleteAsync(UserId, id, ct);
        return Ok(new { deleted, archived = !deleted });
    }
}
