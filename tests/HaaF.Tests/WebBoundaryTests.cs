using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using HaaF.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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
    public async Task AnonymousEarthRequestRedirectsToLogin()
    {
        await using var factory = new HaaFApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/earth");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
        Assert.Contains("blazor.web.js", html);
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

    private sealed class HaaFApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            _connection.Open();
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<HaaFDbContext>();
                services.RemoveAll<DbContextOptions<HaaFDbContext>>();
                services.AddDbContext<HaaFDbContext>(options => options.UseSqlite(_connection));
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "ReviewTest";
                    options.DefaultChallengeScheme = "ReviewTest";
                    options.DefaultForbidScheme = "ReviewTest";
                }).AddScheme<AuthenticationSchemeOptions, ReviewTestAuthenticationHandler>("ReviewTest", _ => { });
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
