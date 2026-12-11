using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace StavSpendingTracker.UI.Services;

/// <summary>
/// Works out who is signed in by asking the API (the auth cookie is HttpOnly so the browser
/// app can't read it directly). Login/register/logout go through ASP.NET Identity's endpoints.
/// </summary>
public class CookieAuthStateProvider(HttpClient http) : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    private record InfoResponse(string Email);

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var response = await http.GetAsync("api/account/manage/info");
            if (!response.IsSuccessStatusCode)
                return Anonymous;

            if (response.Content.Headers.ContentType?.MediaType?.Contains("json") != true)
            {
                // Typically means the UI project was started on its own (Blazor dev server) instead of the API.
                Console.Error.WriteLine(
                    "The API did not respond with JSON. Run the StavSpendingTracker.Api project - it hosts this UI and the /api endpoints.");
                return Anonymous;
            }

            var info = await response.Content.ReadFromJsonAsync<InfoResponse>();
            if (info is null)
                return Anonymous;

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, info.Email), new Claim(ClaimTypes.Email, info.Email)],
                authenticationType: "Identity.Application");
            return new AuthenticationState(new ClaimsPrincipal(identity));
        }
        catch (HttpRequestException)
        {
            return Anonymous;
        }
    }

    /// <returns>An error message, or null on success.</returns>
    public async Task<string?> LoginAsync(string email, string password)
    {
        var response = await http.PostAsJsonAsync("api/account/login?useCookies=true", new { email, password });
        if (!response.IsSuccessStatusCode)
            return "Incorrect email or password.";

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        return null;
    }

    /// <returns>An error message, or null on success.</returns>
    public async Task<string?> RegisterAsync(string email, string password)
    {
        var response = await http.PostAsJsonAsync("api/account/register", new { email, password });
        if (!response.IsSuccessStatusCode)
            return await HttpErrors.ReadMessageAsync(response);

        return await LoginAsync(email, password);
    }

    public async Task LogoutAsync()
    {
        await http.PostAsync("api/account/logout", null);
        NotifyAuthenticationStateChanged(Task.FromResult(Anonymous));
    }

    public async Task<bool> IsRegistrationEnabledAsync()
    {
        try
        {
            var result = await http.GetFromJsonAsync<RegistrationStatus>("api/account/registration-enabled");
            return result?.Enabled ?? false;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    private record RegistrationStatus(bool Enabled);
}
