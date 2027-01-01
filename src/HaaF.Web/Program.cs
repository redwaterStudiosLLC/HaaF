using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using HaaF.Web.Components;
using HaaF.Web.Data;
using HaaF.Web.HaaS;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();

builder.Services.AddDbContext<HaaFDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("HaaFDatabase")));
builder.Services.AddScoped<InvitationRedemptionService>();
builder.Services.AddScoped<AdministratorBootstrapper>();
builder.Services.AddSingleton<HaaSClientGate>();

builder.Services.AddIdentityCore<HaaFUser>(options =>
{
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.User.RequireUniqueEmail = true;
})
.AddRoles<IdentityRole<Guid>>()
.AddEntityFrameworkStores<HaaFDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders();

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
});

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("haas", limiter =>
    {
        limiter.PermitLimit = 20;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});

builder.Services.Configure<HaaSOptions>(builder.Configuration.GetSection(HaaSOptions.SectionName));
builder.Services.AddHttpClient<IHaaSClient, HaaSClient>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<HaaSOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

await BootstrapAdministratorAsync(app);

app.MapHealthChecks("/health");

app.MapPost("/api/auth/login", async (
    [FromForm] LoginForm form,
    SignInManager<HaaFUser> signInManager,
    CancellationToken cancellationToken) =>
{
    var user = await signInManager.UserManager.FindByNameAsync(form.Username.Trim());
    if (user is null)
    {
        return Results.Unauthorized();
    }

    var result = await signInManager.PasswordSignInAsync(user, form.Password, true, true);
    return result.Succeeded ? Results.Redirect("/earth") : Results.Unauthorized();
})
.RequireRateLimiting("auth");

app.MapPost("/api/auth/logout", async (
    HttpContext context,
    IAntiforgery antiforgery,
    SignInManager<HaaFUser> signInManager) =>
{
    try
    {
        await antiforgery.ValidateRequestAsync(context);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest("Invalid antiforgery token.");
    }

    await signInManager.SignOutAsync();
    return Results.Redirect("/login");
}).RequireAuthorization();

app.MapPost("/api/invitations", async (
    ClaimsPrincipal principal,
    [FromForm] InvitationForm form,
    HaaFDbContext db,
    CancellationToken cancellationToken) =>
{
    if (!principal.IsInRole("Administrator") && !principal.HasClaim("HaaF.Admin", "true"))
    {
        return Results.Forbid();
    }

    var email = form.Email.Trim();
    if (email.Length > 320 || !email.Contains('@'))
    {
        return Results.BadRequest("A valid invitation email is required.");
    }

    var issuerId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!Guid.TryParse(issuerId, out var issuerGuid))
    {
        return Results.Forbid();
    }

    var bytes = RandomNumberGenerator.GetBytes(32);
    var token = Convert.ToHexString(bytes).ToLowerInvariant();
    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    db.Invitations.Add(new Invitation
    {
        Id = Guid.NewGuid(),
        TokenHash = hash,
        Email = email,
        IssuedByUserId = issuerGuid,
        IssuedAtUtc = DateTimeOffset.UtcNow,
        ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(72)
    });
    await db.SaveChangesAsync(cancellationToken);

    return Results.Ok(new { invitationToken = token, expiresAtUtc = DateTimeOffset.UtcNow.AddHours(72) });
})
.RequireAuthorization()
.RequireRateLimiting("auth");

app.MapPost("/api/auth/redeem", async (
    [FromForm] RedeemForm form,
    InvitationRedemptionService redemption,
    SignInManager<HaaFUser> signInManager,
    CancellationToken cancellationToken) =>
{
    var result = await redemption.RedeemAsync(
        form.Token, form.Email, form.Username, form.Password, cancellationToken);
    if (!result.Succeeded)
    {
        return Results.BadRequest(result.Failure == InvitationRedemptionFailure.AccountRejected
            ? "Account details were rejected. Check the password requirements or choose a different username."
            : "The invitation is invalid, expired, already used, or does not match the email.");
    }

    await signInManager.SignInAsync(result.User!, isPersistent: true);
    return Results.Redirect("/earth");
})
.RequireRateLimiting("auth");

app.MapGet("/api/haas/events/date-map", async (
    [FromQuery] string from,
    [FromQuery] string through,
    [FromQuery] string hemisphere,
    IHaaSClient haas,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(hemisphere))
    {
        hemisphere = "Northern";
    }
    var result = await haas.GetDateMapAsync(from, through, hemisphere, cancellationToken);
    return Results.Ok(result);
})
.RequireAuthorization()
.RequireRateLimiting("haas");

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

static async Task BootstrapAdministratorAsync(WebApplication app)
{
    var username = app.Configuration["HAAF_BOOTSTRAP_ADMIN_USERNAME"];
    var email = app.Configuration["HAAF_BOOTSTRAP_ADMIN_EMAIL"];
    var password = app.Configuration["HAAF_BOOTSTRAP_ADMIN_PASSWORD"];
    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
    {
        return;
    }

    try
    {
        using var scope = app.Services.CreateScope();
        var bootstrapper = scope.ServiceProvider.GetRequiredService<AdministratorBootstrapper>();
        var result = await bootstrapper.CreateFirstAdministratorAsync(username, email, password);
        if (!result.Succeeded)
        {
            app.Logger.LogWarning("The bootstrap administrator was not created: {Errors}",
                string.Join("; ", result.Errors.Select(x => x.Description)));
        }
    }
    catch (Exception exception) when (exception is DbUpdateException or Microsoft.Data.SqlClient.SqlException)
    {
        app.Logger.LogWarning("The HaaF database is unavailable during bootstrap; migrations and live database setup are required.");
    }
}

public sealed record LoginForm(string Username, string Password);
public sealed record InvitationForm(string Email);
public sealed record RedeemForm(string Token, string Email, string Username, string Password);

public partial class Program;
