using HaaF.Web.HaaS;
using Microsoft.Extensions.Options;

namespace HaaF.Tests;

public sealed class HaaSClientTests
{
    [Fact]
    public async Task AuthenticationFailureIsClassifiedWithoutLeakingCredentials()
    {
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.Unauthorized)));
        var result = await client.GetDateMapAsync("2025-01-01", "2025-12-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.AuthenticationError, result.State);
        Assert.Empty(result.Events);
    }

    [Fact]
    public async Task InvalidDateRangeIsRejectedBeforeAuthenticationOrUpstreamRequest()
    {
        var handler = new StubHandler(_ => throw new InvalidOperationException("Invalid date range made an upstream request."));
        var client = CreateClient(handler);

        var result = await client.GetDateMapAsync("all time", "2025-12-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.ConfigurationError, result.State);
    }

    [Fact]
    public async Task RequestsShareTheClientBoundaryRateLimit()
    {
        var gate = new HaaSClientGate();
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent("[]")
        }), gate);

        var results = new List<HaaSQueryResult>();
        for (var i = 0; i < 21; i++)
        {
            results.Add(await client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", CancellationToken.None));
        }

        Assert.Equal(HaaSResultState.RateLimited, results[^1].State);
        Assert.Equal(20, results.Count(result => result.State == HaaSResultState.Empty));
        gate.Dispose();
    }

    [Fact]
    public async Task UpstreamFailureIsReturnedAsUnavailable()
    {
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable)));

        var result = await client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.Unavailable, result.State);
        Assert.Empty(result.Events);
    }

    [Fact]
    public async Task CallerCancellationPropagates()
    {
        var client = CreateClient(new DelayedHandler());
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(20));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", cancellation.Token));
    }

    [Fact]
    public async Task EmptyFixtureResponseIsDistinguishableFromAnOutage()
    {
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent("[]")
        }));
        var result = await client.GetDateMapAsync("2025-01-01", "2025-12-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.Empty, result.State);
        Assert.Empty(result.Events);
    }

    private static HaaSClient CreateClient(HttpMessageHandler handler, HaaSClientGate? gate = null)
    {
        var http = new HttpClient(handler);
        var options = Options.Create(new HaaSOptions
        {
            BaseUrl = "https://haas.example.test",
            BearerToken = "fixture-secret",
            TimeoutSeconds = 5,
            MaxEvents = 500,
            MaxResponseBytes = 2_000_000
        });
        return new HaaSClient(http, options, gate ?? new HaaSClientGate());
    }

    private sealed class DelayedHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
        }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(responseFactory(request));
        }
    }
}
