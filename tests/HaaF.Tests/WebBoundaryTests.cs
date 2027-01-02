using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using HaaF.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HaaF.Tests;

public sealed class WebBoundaryTests
{
    [Fact]
    public async Task CesiumModuleIsServedAndHaaSEndpointRequiresAuthentication()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var moduleResponse = await client.GetAsync("/js/cesium-poc.js");
        var module = await moduleResponse.Content.ReadAsStringAsync();
        var protectedResponse = await client.GetAsync("/api/haas/events/date-map?from=2025-01-01&through=2025-01-31&hemisphere=Northern");

        Assert.Equal(HttpStatusCode.OK, moduleResponse.StatusCode);
        Assert.Contains("createViewer", module);
        Assert.Contains("moveEnd", module);
        Assert.Contains("moveStart", module);
        Assert.Contains("NotifySettledCameraAsync", module);
        Assert.Contains("Source: Esri, Vantor, Earthstar Geographics, and the GIS User Community", module);
        Assert.DoesNotContain("Maxar", module, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("HaaS__BearerToken", module, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("HaaS__Username", module, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("HaaS__Password", module, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Unauthorized, protectedResponse.StatusCode);
    }

    [Fact]
    public async Task AnonymousUserCannotLogoutOrAccessInvitationIssuer()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var logoutResponse = await client.PostAsync("/api/auth/logout", new FormUrlEncodedContent([]));
        var invitationResponse = await client.PostAsync("/api/invitations", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "new@example.test"
        }));

        Assert.Equal(HttpStatusCode.Unauthorized, logoutResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, invitationResponse.StatusCode);
    }

    [Fact]
    public async Task AuthenticationAndInvitationFormPostsRejectMissingAntiforgeryTokens()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var requests = new (string Path, Dictionary<string, string> Fields, bool Admin)[]
        {
            ("/api/auth/login", new() { ["Username"] = "nobody", ["Password"] = "ValidPassword-123A" }, false),
            ("/api/auth/redeem", new() { ["Token"] = "invalid", ["Email"] = "nobody@example.test", ["Username"] = "nobody", ["Password"] = "ValidPassword-123A" }, false),
            ("/api/invitations", new() { ["Email"] = "invitee@example.test" }, true)
        };

        foreach (var (path, fields, admin) in requests)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = new FormUrlEncodedContent(fields)
            };
            if (admin)
            {
                request.Headers.Add("X-Test-User", "review-admin");
                request.Headers.Add("X-Test-Admin", "true");
            }

            var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task UninvitedRegistrationEndpointIsNotMapped()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.PostAsync("/api/auth/register", new FormUrlEncodedContent(new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SuccessfulInvitationRedemptionCreatesAndSignsInTheInvitedUser()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HaaFDbContext>();
            await db.Database.EnsureCreatedAsync();
            const string token = "single-use-fixture-token";
            db.Invitations.Add(new Invitation
            {
                Id = Guid.NewGuid(),
                TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant(),
                Email = "invitee@example.test",
                IssuedByUserId = Guid.NewGuid(),
                IssuedAtUtc = DateTimeOffset.UtcNow,
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(1)
            });
            await db.SaveChangesAsync();
        }

        var redeemPage = await client.GetStringAsync("/redeem");
        var antiForgeryToken = ExtractAntiforgeryToken(redeemPage);
        using var redemption = await client.PostAsync("/api/auth/redeem", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = antiForgeryToken,
            ["Token"] = "single-use-fixture-token",
            ["Email"] = "invitee@example.test",
            ["Username"] = "invited-user",
            ["Password"] = "ValidPassword-123A"
        }));

        Assert.Equal(HttpStatusCode.Redirect, redemption.StatusCode);
        Assert.Equal("/earth", redemption.Headers.Location?.OriginalString);
        using var scopeAfter = factory.Services.CreateScope();
        var created = await scopeAfter.ServiceProvider.GetRequiredService<UserManager<HaaFUser>>().FindByNameAsync("invited-user");
        Assert.NotNull(created);
        var authenticatedResponse = await client.GetAsync("/api/haas/events/date-map?from=2025-01-01&through=2025-01-31&hemisphere=Northern");
        Assert.Equal(HttpStatusCode.OK, authenticatedResponse.StatusCode);
    }

    [Fact]
    public async Task LoginAndLogoutSucceedWithAntiforgeryTokens()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<HaaFDbContext>().Database.EnsureCreatedAsync();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<HaaFUser>>();
            var result = await users.CreateAsync(new HaaFUser
            {
                Id = Guid.NewGuid(),
                UserName = "login-user",
                Email = "login-user@example.test",
                EmailConfirmed = true
            }, "ValidPassword-123A");
            Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        var loginPage = await client.GetStringAsync("/login");
        using var loginResponse = await client.PostAsync("/api/auth/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ExtractAntiforgeryToken(loginPage),
            ["Username"] = "login-user",
            ["Password"] = "ValidPassword-123A"
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Equal("/earth", loginResponse.Headers.Location?.OriginalString);

        var logoutPage = await client.GetStringAsync("/login");
        using var logoutResponse = await client.PostAsync("/api/auth/logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ExtractAntiforgeryToken(logoutPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.Equal("/login", logoutResponse.Headers.Location?.OriginalString);
        var protectedResponse = await client.GetAsync("/api/haas/events/date-map?from=2025-01-01&through=2025-01-31&hemisphere=Northern");
        Assert.Equal(HttpStatusCode.Unauthorized, protectedResponse.StatusCode);
    }

    [Fact]
    public async Task AnonymousProtectedPagesRedirectToLogin()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        foreach (var path in new[] { "/earth", "/home", "/admin" })
        {
            var response = await client.GetAsync(path);

            Assert.Equal(HttpStatusCode.Found, response.StatusCode);
            Assert.Contains("/login", response.Headers.Location!.OriginalString);
        }
    }

    [Fact]
    public async Task AuthenticatedEarthRouteRendersInteractiveGlobeHost()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/earth");
        request.Headers.Add("X-Test-User", "review-user");

        var response = await client.SendAsync(request);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("haaf-cesium", html);
        Assert.Contains("workspace-nav", html);
        Assert.Contains("sagas-panel", html);
        Assert.Contains("actors-panel", html);
        Assert.Contains("places-panel", html);
        Assert.Contains("Search Sagas", html);
        Assert.Contains("Search Actors", html);
        Assert.Contains("Search Places", html);
        Assert.Contains("blazor.web.js", html);
        Assert.DoesNotContain("https://localhost:60160", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("BearerToken", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AuthenticatedNonAdministratorCannotIssueInvitations()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var loginRequest = new HttpRequestMessage(HttpMethod.Get, "/login");
        loginRequest.Headers.Add("X-Test-User", "review-user");
        using var loginResponse = await client.SendAsync(loginRequest);
        var loginPage = await loginResponse.Content.ReadAsStringAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/invitations")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiforgeryToken(loginPage),
                ["Email"] = "invitee@example.test"
            })
        };
        request.Headers.Add("X-Test-User", "review-user");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AuthenticatedLogoutRejectsMissingAntiforgeryToken()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Add("X-Test-User", "review-user");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LoginAndRedemptionPagesRenderAntiforgeryTokens()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var login = await client.GetStringAsync("/login");
        var redeem = await client.GetStringAsync("/redeem");

        Assert.Contains("__RequestVerificationToken", login);
        Assert.Contains("__RequestVerificationToken", redeem);
    }

    private static string ExtractAntiforgeryToken(string html)
    {
        var input = Regex.Match(html, "<input[^>]*__RequestVerificationToken[^>]*>");
        var value = input.Success ? Regex.Match(input.Value, "value=\\\"([^\\\"]+)\\\"") : Match.Empty;
        Assert.True(value.Success, "The form did not render a value-bearing antiforgery token.");
        return WebUtility.HtmlDecode(value.Groups[1].Value);
    }

    private sealed class HaaFApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            _connection.Open();
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<HaaFDbContext>();
                services.RemoveAll<DbContextOptions<HaaFDbContext>>();
                services.RemoveAll<Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsConfiguration<HaaFDbContext>>();
                services.AddDbContext<HaaFDbContext>(options => options.UseSqlite(_connection));
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "ReviewDispatcher";
                    options.DefaultChallengeScheme = "ReviewDispatcher";
                    options.DefaultForbidScheme = "ReviewDispatcher";
                })
                .AddPolicyScheme("ReviewDispatcher", "Review test or Identity cookie", options =>
                {
                    options.ForwardDefaultSelector = context => context.Request.Headers.ContainsKey("X-Test-User")
                        ? "ReviewTest"
                        : IdentityConstants.ApplicationScheme;
                })
                .AddScheme<AuthenticationSchemeOptions, ReviewTestAuthenticationHandler>("ReviewTest", _ => { });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection.Dispose();
            }
        }
    }
}
