using System.Globalization;
using System.Security.Claims;
using FoodBudget.Infrastructure;
using FoodBudget.Infrastructure.Data;
using FoodBudget.Infrastructure.Identity;
using FoodBudget.Web.Components;
using FoodBudget.Web.Components.Account;
using FoodBudget.Web.Localization;
using FoodBudget.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    var originalOnValidatePrincipal = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        if (originalOnValidatePrincipal is not null)
        {
            await originalOnValidatePrincipal(context);
        }

        if (context.Principal is null)
        {
            return;
        }

        var userId = context.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        var exists = await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId);
        if (!exists)
        {
            context.HttpContext.Items["SessionExpired"] = true;
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };

    var originalOnRedirectToLogin = options.Events.OnRedirectToLogin;
    options.Events.OnRedirectToLogin = async context =>
    {
        if (context.HttpContext.Items.ContainsKey("SessionExpired"))
        {
            var separator = context.RedirectUri.Contains('?') ? "&" : "?";
            context.RedirectUri = $"{context.RedirectUri}{separator}reason=session_expired";
        }

        await originalOnRedirectToLogin(context);
    };
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

var supportedCultures = new[] { "en", "ru" };
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.SetDefaultCulture("en")
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);

    options.RequestCultureProviders =
    [
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    ];
});

var app = builder.Build();

await EnsureDatabaseMigratedAsync(app.Services, app.Configuration);

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseRequestLocalization();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapGet("/Culture/Set", async (
    string? culture,
    string? redirectUri,
    HttpContext httpContext,
    UserManager<ApplicationUser> userManager) =>
{
    var normalized = string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";
    httpContext.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(normalized)),
        new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            HttpOnly = false,
            SameSite = SameSiteMode.Lax,
            Secure = httpContext.Request.IsHttps
        });

    if (httpContext.User.Identity?.IsAuthenticated == true)
    {
        var user = await userManager.GetUserAsync(httpContext.User);
        if (user is not null && !string.Equals(user.PreferredCulture, normalized, StringComparison.Ordinal))
        {
            user.PreferredCulture = normalized;
            await userManager.UpdateAsync(user);
        }
    }

    var safeRedirect = !string.IsNullOrWhiteSpace(redirectUri) && Uri.IsWellFormedUriString(redirectUri, UriKind.Relative) && !redirectUri.StartsWith("//", StringComparison.Ordinal)
        ? redirectUri
        : "/";

    return Results.LocalRedirect(safeRedirect);
});

app.MapPost("/Theme/Set", async (
    string? theme,
    HttpContext httpContext,
    UserManager<ApplicationUser> userManager) =>
{
    var normalized = string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase) ? "dark" : "light";
    var user = await userManager.GetUserAsync(httpContext.User);
    if (user is not null && !string.Equals(user.PreferredTheme, normalized, StringComparison.Ordinal))
    {
        user.PreferredTheme = normalized;
        await userManager.UpdateAsync(user);
    }

    return Results.Ok(new { theme = normalized });
}).DisableAntiforgery();

app.MapGet("/Account/ForceLogout", async (string? reason, HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
    await httpContext.SignOutAsync(IdentityConstants.ExternalScheme);
    var target = string.Equals(reason, "session_expired", StringComparison.OrdinalIgnoreCase)
        ? "/Account/Login?reason=session_expired"
        : "/Account/Login";
    return Results.LocalRedirect(target);
}).AllowAnonymous();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

app.Run();

static async Task EnsureDatabaseMigratedAsync(IServiceProvider services, IConfiguration configuration)
{
    var connectionString = configuration.GetConnectionString("DefaultConnection");
    if (!string.IsNullOrWhiteSpace(connectionString))
    {
        var csb = new SqliteConnectionStringBuilder(connectionString);
        if (!string.IsNullOrWhiteSpace(csb.DataSource) && csb.DataSource != ":memory:")
        {
            var dbDirectory = Path.GetDirectoryName(Path.GetFullPath(csb.DataSource));
            if (!string.IsNullOrEmpty(dbDirectory))
            {
                Directory.CreateDirectory(dbDirectory);
            }
        }
    }

    await using var scope = services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await SeedData.EnsureSeededAsync(db);
}

public partial class Program;
