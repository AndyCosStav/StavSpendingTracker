using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using StavSpendingTracker.Api.Infrastructure;
using StavSpendingTracker.DAL;
using StavSpendingTracker.Domain.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SpendingTracker")
    ?? throw new InvalidOperationException("Connection string 'SpendingTracker' is not configured.");

// Keep the password out of appsettings.json: supply it via user-secrets or the Database__Password env var.
if (builder.Configuration["Database:Password"] is { Length: > 0 } dbPassword)
{
    connectionString = new Npgsql.NpgsqlConnectionStringBuilder(connectionString) { Password = dbPassword }.ConnectionString;
}

// ---- Data + domain ----
builder.Services.AddDataAccess(connectionString);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<SpendingService>();

// ---- Auth: ASP.NET Core Identity with cookie sign-in ----
builder.Services.AddAuthorization();
builder.Services
    .AddIdentityApiEndpoints<AppUser>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 8;
        o.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<SpendingDbContext>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "spending.auth";
    o.ExpireTimeSpan = TimeSpan.FromDays(30);
    o.SlidingExpiration = true;
    // This is an API - answer with status codes rather than redirecting to a login page.
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
});

// Persist the keys that protect auth cookies (e.g. to a Docker volume) so restarts don't log everyone out.
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
        .SetApplicationName("StavSpendingTracker");
}

// ---- Plumbing ----
builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var app = builder.Build();

if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<SpendingDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.UseWebAssemblyDebugging();

// Lock down sign-ups once your own account exists by setting Auth:AllowRegistration=false.
var allowRegistration = app.Configuration.GetValue("Auth:AllowRegistration", true);
app.Use(async (ctx, next) =>
{
    if (!allowRegistration && ctx.Request.Path.StartsWithSegments("/api/account/register"))
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        await ctx.Response.WriteAsJsonAsync(new { title = "Registration is disabled." });
        return;
    }
    await next();
});

// Serves the Blazor WebAssembly app (including _framework files) from the UI project.
app.MapStaticAssets();

app.UseAuthentication();
app.UseAuthorization();

// /api/account/register, /api/account/login?useCookies=true, /api/account/manage/info, ...
app.MapGroup("/api/account").MapIdentityApi<AppUser>();
app.MapControllers();

// Unknown /api routes should 404, everything else falls through to the Blazor app.
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
