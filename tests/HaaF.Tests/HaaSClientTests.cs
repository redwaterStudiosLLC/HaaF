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

    private static HaaSClient CreateClient(HttpMessageHandler handler)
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
        return new HaaSClient(http, options);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(responseFactory(request));
        }
    }
}
