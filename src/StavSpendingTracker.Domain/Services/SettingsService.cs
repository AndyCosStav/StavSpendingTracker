using StavSpendingTracker.Domain.Contracts;
using StavSpendingTracker.Domain.Entities;
using StavSpendingTracker.Domain.Exceptions;
using StavSpendingTracker.Domain.Repositories;

namespace StavSpendingTracker.Domain.Services;

public class SettingsService(IUserSettingsRepository settingsRepo, ICategoryRepository categories)
{
    public async Task<UserSettingsDto> GetAsync(string userId, CancellationToken ct = default)
    {
        var s = await EnsureInitialisedAsync(userId, ct);
        return new UserSettingsDto(s.PayDayOfMonth, s.CurrencySymbol);
    }

    public async Task<UserSettingsDto> UpdateAsync(string userId, UserSettingsDto request, CancellationToken ct = default)
    {
        if (request.PayDayOfMonth is < 1 or > 31)
            throw new DomainValidationException("Pay day must be between 1 and 31.");
        var symbol = request.CurrencySymbol?.Trim() ?? string.Empty;
        if (symbol.Length is 0 or > 5)
            throw new DomainValidationException("Currency symbol must be 1-5 characters.");

        var s = await EnsureInitialisedAsync(userId, ct);
        s.PayDayOfMonth = request.PayDayOfMonth;
        s.CurrencySymbol = symbol;
        await settingsRepo.UpdateAsync(s, ct);
        return new UserSettingsDto(s.PayDayOfMonth, s.CurrencySymbol);
    }

    /// <summary>Creates settings and the default categories the first time a user is seen.</summary>
    public async Task<UserSettings> EnsureInitialisedAsync(string userId, CancellationToken ct = default)
    {
        var existing = await settingsRepo.GetAsync(userId, ct);
        if (existing is not null)
            return existing;

        var settings = new UserSettings { UserId = userId };
        await settingsRepo.AddAsync(settings, ct);

        if ((await categories.GetAllAsync(userId, ct)).Count == 0)
        {
            await categories.AddRangeAsync(DefaultCategories.All.Select(d => new Category
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Name = d.Name,
                Color = d.Color,
            }), ct);
        }

        return settings;
    }
}
