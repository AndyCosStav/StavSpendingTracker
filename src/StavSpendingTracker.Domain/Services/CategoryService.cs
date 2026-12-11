using System.Text.RegularExpressions;
using StavSpendingTracker.Domain.Contracts;
using StavSpendingTracker.Domain.Entities;
using StavSpendingTracker.Domain.Exceptions;
using StavSpendingTracker.Domain.Repositories;

namespace StavSpendingTracker.Domain.Services;

public partial class CategoryService(
    ICategoryRepository categories,
    IExpenseRepository expenses,
    SettingsService settings)
{
    public async Task<List<CategoryDto>> GetAllAsync(string userId, CancellationToken ct = default)
    {
        // First visit for a user creates their settings and default categories.
        await settings.EnsureInitialisedAsync(userId, ct);
        var all = await categories.GetAllAsync(userId, ct);
        return all.OrderBy(c => c.IsArchived).ThenBy(c => c.Name).Select(ToDto).ToList();
    }

    public async Task<CategoryDto> CreateAsync(string userId, SaveCategoryRequest request, CancellationToken ct = default)
    {
        var (name, color) = await ValidateAsync(userId, request, null, ct);
        var category = new Category
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            Color = color,
            IsArchived = request.IsArchived,
        };
        await categories.AddRangeAsync([category], ct);
        return ToDto(category);
    }

    public async Task<CategoryDto> UpdateAsync(string userId, Guid id, SaveCategoryRequest request, CancellationToken ct = default)
    {
        var category = await categories.GetAsync(userId, id, ct) ?? throw new NotFoundException("Category not found.");
        var (name, color) = await ValidateAsync(userId, request, id, ct);
        category.Name = name;
        category.Color = color;
        category.IsArchived = request.IsArchived;
        await categories.UpdateAsync(category, ct);
        return ToDto(category);
    }

    /// <summary>Deletes a category if unused; otherwise archives it so history stays intact.</summary>
    public async Task<bool> DeleteAsync(string userId, Guid id, CancellationToken ct = default)
    {
        var category = await categories.GetAsync(userId, id, ct) ?? throw new NotFoundException("Category not found.");
        if (await expenses.AnyForCategoryAsync(userId, id, ct))
        {
            category.IsArchived = true;
            await categories.UpdateAsync(category, ct);
            return false;
        }

        await categories.DeleteAsync(category, ct);
        return true;
    }

    private async Task<(string Name, string Color)> ValidateAsync(
        string userId, SaveCategoryRequest request, Guid? id, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 50)
            throw new DomainValidationException("Category name must be between 1 and 50 characters.");
        if (await categories.NameExistsAsync(userId, name, id, ct))
            throw new DomainValidationException($"You already have a category called '{name}'.");

        var color = string.IsNullOrWhiteSpace(request.Color) ? "#6c757d" : request.Color.Trim();
        if (!HexColour().IsMatch(color))
            throw new DomainValidationException("Colour must be a hex value like #4e79a7.");

        return (name, color);
    }

    internal static CategoryDto ToDto(Category c) => new(c.Id, c.Name, c.Color, c.IsArchived);

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColour();
}
