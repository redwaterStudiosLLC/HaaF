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

app.MapPost("/api/auth/logout", async (SignInManager<HaaFUser> signInManager) =>
{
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
    HaaFDbContext db,
    UserManager<HaaFUser> users,
    SignInManager<HaaFUser> signInManager,
    CancellationToken cancellationToken) =>
{
    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(form.Token.Trim()))).ToLowerInvariant();
    var invitation = await db.Invitations.FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
    if (invitation is null || invitation.RedeemedAtUtc is not null || invitation.ExpiresAtUtc <= DateTimeOffset.UtcNow)
    {
        return Results.BadRequest("The invitation is invalid, expired, or already used.");
    }

    if (!string.Equals(invitation.Email, form.Email.Trim(), StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest("The invitation email does not match.");
    }

    if (await users.FindByEmailAsync(invitation.Email) is not null)
    {
        return Results.BadRequest("An account already exists for this email.");
    }

    var user = new HaaFUser
    {
        Id = Guid.NewGuid(),
        UserName = form.Username.Trim(),
        Email = invitation.Email,
        EmailConfirmed = true
    };

    var create = await users.CreateAsync(user, form.Password);
    if (!create.Succeeded)
    {
        return Results.BadRequest(string.Join(" ", create.Errors.Select(x => x.Description)));
    }

    invitation.RedeemedAtUtc = DateTimeOffset.UtcNow;
    invitation.RedeemedByUserId = user.Id;
    await db.SaveChangesAsync(cancellationToken);

    await signInManager.SignInAsync(user, isPersistent: true);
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
    var password = app.Configuration["HAAF_BOOTSTRAP_ADMIN_PASSWORD"];
    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
    {
        return;
    }

    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HaaFDbContext>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<HaaFUser>>();

        if (!await roles.RoleExistsAsync("Administrator"))
        {
            await roles.CreateAsync(new IdentityRole<Guid> { Id = Guid.NewGuid(), Name = "Administrator", NormalizedName = "ADMINISTRATOR" });
        }

        var user = await users.FindByNameAsync(username);
        if (user is null)
        {
            user = new HaaFUser { Id = Guid.NewGuid(), UserName = username, EmailConfirmed = true };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                app.Logger.LogWarning("The bootstrap administrator was not created: {Errors}",
                    string.Join("; ", created.Errors.Select(x => x.Description)));
                return;
            }
        }

        if (!await users.IsInRoleAsync(user, "Administrator"))
        {
            await users.AddToRoleAsync(user, "Administrator");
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
