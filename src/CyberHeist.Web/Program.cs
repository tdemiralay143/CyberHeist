using System.Security.Claims;
using CyberHeist.Application;
using CyberHeist.Web.Components;
using CyberHeist.Web.Services.ApiClients;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGameEngine();

string apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5218";
builder.Services.AddHttpClient(ApiClientBase.ClientName, client =>
{
    client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddScoped<IAuthApiClient, AuthApiClient>();
builder.Services.AddScoped<IGameSaveApiClient, GameSaveApiClient>();
builder.Services.AddScoped<ILeaderboardApiClient, LeaderboardApiClient>();
builder.Services.AddScoped<IHeatmapApiClient, HeatmapApiClient>();
builder.Services.AddScoped<IAdminApiClient, AdminApiClient>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "CyberHeist.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.SlidingExpiration = false;
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
    });

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "CyberHeist.Web", build = "static-assets-v3" }));

app.MapPost("/Account/GuestLogin", async (
    HttpContext httpContext,
    IAntiforgery antiforgery,
    IAuthApiClient authApiClient) =>
{
    try
    {
        await antiforgery.ValidateRequestAsync(httpContext);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest();
    }

    var result = await authApiClient.GuestLoginAsync(httpContext.RequestAborted);
    if (!result.IsSuccess || result.Data is null)
    {
        return Results.LocalRedirect("/Account/Login");
    }

    var auth = result.Data;
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, auth.UserId),
        new(ClaimTypes.Email, auth.Email),
        new(ClaimTypes.Name, string.IsNullOrWhiteSpace(auth.DisplayName) ? auth.Email : auth.DisplayName),
        new("access_token", auth.Token)
    };

    foreach (string role in auth.Roles)
    {
        if (!string.IsNullOrWhiteSpace(role))
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }
    }

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal,
        new AuthenticationProperties
        {
            IsPersistent = false,
            ExpiresUtc = auth.ExpiresAtUtc
        });

    return Results.LocalRedirect("/play");
});

app.MapPost("/Account/Logout", async (
    HttpContext httpContext,
    IAntiforgery antiforgery,
    IAuthApiClient authApiClient) =>
{
    try
    {
        await antiforgery.ValidateRequestAsync(httpContext);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest();
    }

    string? email = httpContext.User.FindFirstValue(ClaimTypes.Email);
    string? accessToken = httpContext.User.FindFirstValue("access_token");
    if (!string.IsNullOrWhiteSpace(accessToken)
        && string.Equals(email?.Trim(), "hacker@cyberheist.local", StringComparison.OrdinalIgnoreCase))
    {
        await authApiClient.ResetGuestSessionAsync(accessToken, httpContext.RequestAborted);
    }

    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.LocalRedirect("/");
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
