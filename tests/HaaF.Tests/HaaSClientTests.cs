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
    public async Task StalledResponseBodyIsBoundedByRequestDeadline()
    {
        var client = CreateClient(new StalledBodyHandler(), timeoutSeconds: 1);

        var result = await client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.Unavailable, result.State);
        Assert.Empty(result.Events);
    }

    [Fact]
    public async Task TransportFailureNearDeadlineReturnsUnavailableInsteadOfThrowing()
    {
        var client = CreateClient(new SlowTransportFailureHandler(), timeoutSeconds: 1);

        var result = await client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.Unavailable, result.State);
        Assert.Contains("timed out", result.Message!, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(result.Events);
    }

    [Fact]
    public async Task UnauthorizedCachedJwtTriggersOneFreshLoginAndRetry()
    {
        var loginCount = 0;
        var dataRequestCount = 0;
        var handler = new StubHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/api/auth/login", StringComparison.Ordinal))
            {
                loginCount++;
                var token = loginCount == 1 ? "expired-token" : "fresh-token";
                var loginPayload = System.Text.Json.JsonSerializer.Serialize(new
                {
                    accessToken = token,
                    expiresAtUtc = DateTimeOffset.UtcNow.AddHours(1),
                    username = "read-only"
                });
                return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
                {
                    Content = new StringContent(loginPayload)
                };
            }

            dataRequestCount++;
            return new HttpResponseMessage(dataRequestCount == 1
                ? System.Net.HttpStatusCode.Unauthorized
                : System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("[]")
            };
        });
        var client = CreateClient(handler, username: "read-only", password: "fixture-password");

        var result = await client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.Empty, result.State);
        Assert.Equal(2, loginCount);
        Assert.Equal(2, dataRequestCount);
    }

    [Fact]
    public async Task StaticBearerTokenIsNotRefreshedAfterUnauthorizedResponse()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.Unauthorized));
        var client = CreateClient(handler);

        var result = await client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.AuthenticationError, result.State);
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

    [Fact]
    public async Task DateMapResponsePreservesEventIdOptionalFieldsAndLongitudeLatitudeOrder()
    {
        const string eventId = "11111111-1111-1111-1111-111111111111";
        const string locationId = "22222222-2222-2222-2222-222222222222";
        var handler = new StubHandler(request =>
        {
            Assert.Equal("/api/events/date-map", request.RequestUri!.AbsolutePath);
            Assert.Equal("?from=2026-12-01&through=2026-12-31&hemisphere=Northern", request.RequestUri.Query);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.False(string.IsNullOrWhiteSpace(request.Headers.Authorization?.Parameter));
            var payload = System.Text.Json.JsonSerializer.Serialize(new[]
            {
                new
                {
                    eventId = Guid.Parse(eventId),
                    name = "Fixture",
                    timeText = "1901",
                    locations = new[]
                    {
                        new
                        {
                            geoJson = "{\"type\":\"Point\",\"coordinates\":[2.3522,48.8566]}",
                            locationId = Guid.Parse(locationId)
                        }
                    }
                }
            }, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(payload)
            };
        });
        var client = CreateClient(handler);

        var result = await client.GetDateMapAsync("2026-12-01", "2026-12-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.Success, result.State);
        var row = Assert.Single(result.Events);
        Assert.Equal(Guid.Parse(eventId), row.EventId);
        Assert.Null(row.Description);
        var location = Assert.Single(row.Locations);
        Assert.Equal(Guid.Parse(locationId), location.LocationId);
        using var geometry = System.Text.Json.JsonDocument.Parse(location.GeoJson);
        var coordinates = geometry.RootElement.GetProperty("coordinates");
        Assert.Equal(2.3522, coordinates[0].GetDouble());
        Assert.Equal(48.8566, coordinates[1].GetDouble());
    }

    [Fact]
    public async Task SameClientRecoversOnNextQueryAfterBoundedUpstreamOutage()
    {
        var requestCount = 0;
        var handler = new StubHandler(_ =>
        {
            requestCount++;
            return requestCount <= 2
                ? new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent("[]") };
        });
        var client = CreateClient(handler);

        var unavailable = await client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", CancellationToken.None);
        var recovered = await client.GetDateMapAsync("2025-01-01", "2025-01-31", "Northern", CancellationToken.None);

        Assert.Equal(HaaSResultState.Unavailable, unavailable.State);
        Assert.Equal(HaaSResultState.Empty, recovered.State);
        Assert.Equal(3, requestCount);
    }

    private static HaaSClient CreateClient(
        HttpMessageHandler handler,
        HaaSClientGate? gate = null,
        string? username = null,
        string? password = null,
        int timeoutSeconds = 5)
    {
        var http = new HttpClient(handler);
        var options = Options.Create(new HaaSOptions
        {
            BaseUrl = "https://haas.example.test",
            BearerToken = username is null ? "fixture-secret" : "",
            Username = username ?? "",
            Password = password ?? "",
            TimeoutSeconds = timeoutSeconds,
            MaxEvents = 500,
            MaxResponseBytes = 2_000_000
        });
        return new HaaSClient(http, options, gate ?? new HaaSClientGate());
    }

    private sealed class SlowTransportFailureHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(850), cancellationToken);
            throw new HttpRequestException("Fixture transport failure.");
        }
    }

    private sealed class StalledBodyHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StreamContent(new StalledReadStream())
            });
    }

    private sealed class StalledReadStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }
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
