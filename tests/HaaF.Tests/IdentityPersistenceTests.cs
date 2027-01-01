using System.Security.Cryptography;
using System.Text;
using HaaF.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HaaF.Tests;

public sealed class IdentityPersistenceTests
{
    [Fact]
    public async Task ExistingOrdinaryAccountIsNotPromotedByBootstrap()
    {
        await using var host = await IdentityTestHost.CreateAsync();
        using var scope = host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<HaaFUser>>();
        var ordinary = new HaaFUser { Id = Guid.NewGuid(), UserName = "existing", Email = "existing@example.test" };
        Assert.True((await users.CreateAsync(ordinary, "ValidPassword-123A")).Succeeded);

        var bootstrapper = scope.ServiceProvider.GetRequiredService<AdministratorBootstrapper>();
        var result = await bootstrapper.CreateFirstAdministratorAsync("existing", "existing@example.test", "ValidPassword-123A");

        Assert.False(result.Succeeded);
        Assert.False(await users.IsInRoleAsync(ordinary, "Administrator"));
    }

    [Fact]
    public async Task BootstrapCreatesNewAdminAndChecksRoleProvisioning()
    {
        await using var host = await IdentityTestHost.CreateAsync();
        using var scope = host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<HaaFUser>>();
        var bootstrapper = scope.ServiceProvider.GetRequiredService<AdministratorBootstrapper>();

        var result = await bootstrapper.CreateFirstAdministratorAsync("root", "root@example.test", "ValidPassword-123A");
        var user = await users.FindByNameAsync("root");

        Assert.True(result.Succeeded);
        Assert.NotNull(user);
        Assert.Equal("root@example.test", user.Email);
        Assert.True(await users.IsInRoleAsync(user, "Administrator"));
    }

    [Fact]
    public async Task InvitationCanBeRedeemedOnceAndCannotBeReused()
    {
        await using var host = await IdentityTestHost.CreateAsync();
        const string token = "one-time-token";
        await host.AddInvitationAsync(token, "invitee@example.test", DateTimeOffset.UtcNow.AddHours(1));

        var redeemed = await host.RedeemAsync(token, "invitee@example.test", "invitee", "ValidPassword-123A");
        var reused = await host.RedeemAsync(token, "invitee@example.test", "another", "ValidPassword-123A");

        Assert.True(redeemed.Succeeded);
        Assert.False(reused.Succeeded);
        Assert.Equal(1, await host.UserCountAsync());
    }

    [Fact]
    public async Task UnknownTokenAndMismatchedEmailAreRejectedWithoutClaimingInvitation()
    {
        await using var host = await IdentityTestHost.CreateAsync();
        const string token = "known-token";
        await host.AddInvitationAsync(token, "invitee@example.test", DateTimeOffset.UtcNow.AddHours(1));

        var unknown = await host.RedeemAsync("unknown-token", "invitee@example.test", "invitee", "ValidPassword-123A");
        var mismatched = await host.RedeemAsync(token, "other@example.test", "invitee", "ValidPassword-123A");
        var invitation = await host.FindInvitationAsync(token);

        Assert.False(unknown.Succeeded);
        Assert.False(mismatched.Succeeded);
        Assert.Equal(0, await host.UserCountAsync());
        Assert.Null(invitation!.RedeemedAtUtc);
        Assert.Null(invitation.RedeemedByUserId);
    }

    [Fact]
    public async Task ConcurrentInvitationRedemptionAllowsAtMostOneAccount()
    {
        await using var host = await IdentityTestHost.CreateAsync();
        const string token = "concurrent-token";
        await host.AddInvitationAsync(token, "invitee@example.test", DateTimeOffset.UtcNow.AddHours(1));

        var first = host.RedeemAsync(token, "invitee@example.test", "invitee-one", "ValidPassword-123A");
        var second = host.RedeemAsync(token, "invitee@example.test", "invitee-two", "ValidPassword-123A");
        var results = await Task.WhenAll(first, second);

        Assert.Single(results, result => result.Succeeded);
        Assert.Single(results, result => !result.Succeeded);
        Assert.Equal(1, await host.UserCountAsync());
    }

    [Fact]
    public async Task ExpiredInvitationIsRejected()
    {
        await using var host = await IdentityTestHost.CreateAsync();
        const string token = "expired-token";
        await host.AddInvitationAsync(token, "invitee@example.test", DateTimeOffset.UtcNow.AddMinutes(-1));

        var result = await host.RedeemAsync(token, "invitee@example.test", "invitee", "ValidPassword-123A");

        Assert.False(result.Succeeded);
        Assert.Equal(0, await host.UserCountAsync());
    }

    [Fact]
    public async Task FailedAccountCreationRollsBackInvitationClaim()
    {
        await using var host = await IdentityTestHost.CreateAsync();
        const string token = "rollback-token";
        await host.AddInvitationAsync(token, "invitee@example.test", DateTimeOffset.UtcNow.AddHours(1));

        var result = await host.RedeemAsync(token, "invitee@example.test", "invitee", "weak");
        var invitation = await host.FindInvitationAsync(token);

        Assert.False(result.Succeeded);
        Assert.Null(invitation!.RedeemedAtUtc);
        Assert.Null(invitation.RedeemedByUserId);
        Assert.Equal(0, await host.UserCountAsync());
    }

    private sealed class IdentityTestHost : IAsyncDisposable
    {
        private readonly Microsoft.Data.Sqlite.SqliteConnection _connection = new("Data Source=:memory:");
        public ServiceProvider Services { get; }

        private IdentityTestHost()
        {
            _connection.Open();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<HaaFDbContext>(options => options.UseSqlite(_connection));
            services.AddIdentityCore<HaaFUser>(options =>
                {
                    options.Password.RequiredLength = 12;
                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireNonAlphanumeric = true;
                    options.User.RequireUniqueEmail = true;
                })
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<HaaFDbContext>();
            services.AddScoped<InvitationRedemptionService>();
            services.AddScoped<AdministratorBootstrapper>();
            Services = services.BuildServiceProvider();
        }

        public static async Task<IdentityTestHost> CreateAsync()
        {
            var host = new IdentityTestHost();
            using var scope = host.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<HaaFDbContext>().Database.EnsureCreatedAsync();
            return host;
        }

        public async Task AddInvitationAsync(string token, string email, DateTimeOffset expiry)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<HaaFDbContext>();
            db.Invitations.Add(new Invitation
            {
                Id = Guid.NewGuid(),
                TokenHash = Hash(token),
                Email = email,
                IssuedByUserId = Guid.NewGuid(),
                IssuedAtUtc = DateTimeOffset.UtcNow,
                ExpiresAtUtc = expiry
            });
            await db.SaveChangesAsync();
        }

        public async Task<InvitationRedemptionResult> RedeemAsync(string token, string email, string username, string password)
        {
            using var scope = Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<InvitationRedemptionService>()
                .RedeemAsync(token, email, username, password, CancellationToken.None);
        }

        public async Task<int> UserCountAsync()
        {
            using var scope = Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<HaaFDbContext>().Users.CountAsync();
        }

        public async Task<Invitation?> FindInvitationAsync(string token)
        {
            using var scope = Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<HaaFDbContext>().Invitations
                .AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == Hash(token));
        }

        public async ValueTask DisposeAsync()
        {
            await Services.DisposeAsync();
            await _connection.DisposeAsync();
        }

        private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}
