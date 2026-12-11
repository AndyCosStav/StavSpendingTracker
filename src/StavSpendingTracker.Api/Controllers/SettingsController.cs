using Microsoft.AspNetCore.Mvc;
using StavSpendingTracker.Domain.Contracts;
using StavSpendingTracker.Domain.Services;

namespace StavSpendingTracker.Api.Controllers;

[Route("api/settings")]
public class SettingsController(SettingsService settings) : ApiControllerBase
{
    [HttpGet]
    public Task<UserSettingsDto> Get(CancellationToken ct) => settings.GetAsync(UserId, ct);

    [HttpPut]
    public Task<UserSettingsDto> Update(UserSettingsDto request, CancellationToken ct) =>
        settings.UpdateAsync(UserId, request, ct);
}
