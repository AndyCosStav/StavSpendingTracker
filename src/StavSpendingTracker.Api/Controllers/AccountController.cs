using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StavSpendingTracker.DAL;

namespace StavSpendingTracker.Api.Controllers;

/// <summary>
/// Extra account actions. Register/login/manage come from ASP.NET Identity's built-in
/// endpoints, mapped under the same /api/account prefix in Program.cs.
/// </summary>
[Route("api/account")]
public class AccountController(SignInManager<AppUser> signInManager, IConfiguration configuration) : ApiControllerBase
{
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return Ok();
    }

    [AllowAnonymous]
    [HttpGet("registration-enabled")]
    public IActionResult RegistrationEnabled() =>
        Ok(new { enabled = configuration.GetValue("Auth:AllowRegistration", true) });
}
