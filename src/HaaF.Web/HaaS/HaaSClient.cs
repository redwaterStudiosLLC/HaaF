using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Globalization;
using Microsoft.Extensions.Options;

namespace HaaF.Web.HaaS;

public sealed class HaaSClient : IHaaSClient
{
    private readonly HttpClient _http;
    private readonly HaaSOptions _options;
    private readonly HaaSClientGate _gate;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _expiresAtUtc;

    public HaaSClient(HttpClient http, IOptions<HaaSOptions> options, HaaSClientGate gate)
    {
        _http = http;
        _options = options.Value;
        _gate = gate;
    }

    public async Task<HaaSQueryResult> GetDateMapAsync(string from, string through, string hemisphere, CancellationToken cancellationToken)
    {
        if (!ValidateBoundedRange(from, through, out var rangeError))
        {
            return new HaaSQueryResult([], HaaSResultState.ConfigurationError, rangeError);
        }

        if (!Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            (!baseUri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) &&
             !(baseUri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) && baseUri.IsLoopback)))
        {
            return new HaaSQueryResult([], HaaSResultState.ConfigurationError,
                "HaaS is not configured with an allowed base URL.");
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
        var requestToken = deadline.Token;

        IDisposable? requestLease;
        try
        {
            requestLease = await _gate.TryAcquireAsync(requestToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return new HaaSQueryResult([], HaaSResultState.Unavailable, "The HaaS request timed out.");
        }

        using (requestLease)
        {
            if (requestLease is null)
            {
                return new HaaSQueryResult([], HaaSResultState.RateLimited,
                    "The HaaS request limit has been reached. Try again shortly.");
            }

            string? accessToken;
            try
            {
                accessToken = await EnsureAccessTokenAsync(requestToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                return new HaaSQueryResult([], HaaSResultState.Unavailable, "The HaaS authentication request timed out.");
            }
            catch (HttpRequestException)
            {
                return new HaaSQueryResult([], HaaSResultState.Unavailable, "The HaaS authentication service could not be reached.");
            }
            catch (System.Text.Json.JsonException)
            {
                return new HaaSQueryResult([], HaaSResultState.Unavailable, "The HaaS authentication response was invalid.");
            }

            if (accessToken is null)
            {
                return new HaaSQueryResult([], HaaSResultState.AuthenticationError,
                    "A HaaS read credential was rejected or is not configured.");
            }

            var relative = $"api/events/date-map?from={Uri.EscapeDataString(from)}&through={Uri.EscapeDataString(through)}&hemisphere={Uri.EscapeDataString(hemisphere)}";
            var authenticationRetried = false;
            var transientRetried = false;

            while (true)
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(baseUri, relative));
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                    using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, requestToken);

                    if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    {
                        if (response.StatusCode == HttpStatusCode.Unauthorized &&
                            !authenticationRetried &&
                            string.IsNullOrWhiteSpace(_options.BearerToken) &&
                            !string.IsNullOrWhiteSpace(_options.Username) &&
                            !string.IsNullOrWhiteSpace(_options.Password))
                        {
                            authenticationRetried = true;
                            try
                            {
                                accessToken = await EnsureAccessTokenAsync(requestToken, accessToken);
                            }
                            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                            {
                                throw;
                            }
                            catch (OperationCanceledException)
                            {
                                return new HaaSQueryResult([], HaaSResultState.Unavailable,
                                    "The HaaS authentication request timed out.");
                            }
                            catch (HttpRequestException)
                            {
                                return new HaaSQueryResult([], HaaSResultState.Unavailable,
                                    "The HaaS authentication service could not be reached.");
                            }
                            catch (System.Text.Json.JsonException)
                            {
                                return new HaaSQueryResult([], HaaSResultState.Unavailable,
                                    "The HaaS authentication response was invalid.");
                            }

                            if (accessToken is not null)
                            {
                                continue;
                            }
                        }

                        return new HaaSQueryResult([], HaaSResultState.AuthenticationError,
                            "The HaaS read credential was rejected.");
                    }

                    if ((int)response.StatusCode is >= 500 or 408 or 429)
                    {
                        if (!transientRetried)
                        {
                            transientRetried = true;
                            await Task.Delay(TimeSpan.FromMilliseconds(250), requestToken);
                            continue;
                        }
                        return new HaaSQueryResult([], HaaSResultState.Unavailable,
                            "The HaaS service is temporarily unavailable.");
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        return new HaaSQueryResult([], HaaSResultState.Unavailable,
                            $"HaaS returned HTTP {(int)response.StatusCode}.");
                    }

                    await using var stream = await response.Content.ReadAsStreamAsync(requestToken);
                    using var limited = new LimitedReadStream(stream, _options.MaxResponseBytes);
                    var rows = await System.Text.Json.JsonSerializer.DeserializeAsync<List<EventDateMapRow>>(limited,
                        new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }, requestToken);

                    if (rows is null)
                    {
                        return new HaaSQueryResult([], HaaSResultState.Unavailable,
                            "HaaS returned an empty or invalid result envelope.");
                    }

                    var payloadBytes = Math.Max(0, (int)limited.Position);
                    if (rows.Count == 0)
                    {
                        return new HaaSQueryResult([], HaaSResultState.Empty, "No Events overlap this date range.", payloadBytes);
                    }

                    if (rows.Count > _options.MaxEvents)
                    {
                        var capped = rows.Take(_options.MaxEvents).ToArray();
                        return new HaaSQueryResult(capped, HaaSResultState.Partial,
                            $"The response was capped at {_options.MaxEvents} Events.", payloadBytes);
                    }

                    return new HaaSQueryResult(rows, HaaSResultState.Success, null, payloadBytes);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (OperationCanceledException)
                {
                    return new HaaSQueryResult([], HaaSResultState.Unavailable,
                        "The HaaS request timed out.");
                }
                catch (Exception exception) when (exception is System.Text.Json.JsonException or InvalidDataException)
                {
                    return new HaaSQueryResult([], HaaSResultState.Unavailable,
                        "HaaS returned an unexpected or oversized response.");
                }
                catch (HttpRequestException)
                {
                    if (!transientRetried)
                    {
                        transientRetried = true;
                        try
                        {
                            await Task.Delay(TimeSpan.FromMilliseconds(250), requestToken);
                        }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (OperationCanceledException)
                        {
                            return new HaaSQueryResult([], HaaSResultState.Unavailable,
                                "The HaaS request timed out.");
                        }
                        continue;
                    }
                    return new HaaSQueryResult([], HaaSResultState.Unavailable,
                        "HaaS could not be reached.");
                }
            }
        }
    }

    private async Task<string?> EnsureAccessTokenAsync(CancellationToken cancellationToken, string? rejectedToken = null)
    {
        if (!string.IsNullOrWhiteSpace(_options.BearerToken))
        {
            return _options.BearerToken;
        }

        if (string.IsNullOrWhiteSpace(_options.Username) || string.IsNullOrWhiteSpace(_options.Password))
        {
            return null;
        }

        if (IsCachedTokenUsable() && !string.Equals(_accessToken, rejectedToken, StringComparison.Ordinal))
        {
            return _accessToken;
        }

        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            if (IsCachedTokenUsable() && !string.Equals(_accessToken, rejectedToken, StringComparison.Ordinal))
            {
                return _accessToken;
            }

            _accessToken = null;
            _expiresAtUtc = default;

            if (!Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var baseUri))
            {
                return null;
            }

            using var login = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUri, "api/auth/login"));
            login.Content = JsonContent.Create(new { username = _options.Username, password = _options.Password });
            using var response = await _http.SendAsync(login, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadFromJsonAsync<HaaSLoginResponse>(
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);
            if (payload is null || string.IsNullOrWhiteSpace(payload.AccessToken))
            {
                return null;
            }

            _accessToken = payload.AccessToken;
            _expiresAtUtc = payload.ExpiresAtUtc;
            return _accessToken;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private bool IsCachedTokenUsable() =>
        !string.IsNullOrWhiteSpace(_accessToken) && _expiresAtUtc > DateTimeOffset.UtcNow.AddMinutes(1);

    public static bool ValidateBoundedRange(string from, string through, out string error)
    {
        if (!DateOnly.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDate) ||
            !DateOnly.TryParseExact(through, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var throughDate))
        {
            error = "Dates must be explicit ISO calendar dates (yyyy-MM-dd); unbounded and ambiguous expressions are not accepted.";
            return false;
        }

        if (throughDate < fromDate)
        {
            error = "The through date is before the from date.";
            return false;
        }

        if (throughDate.DayNumber - fromDate.DayNumber > 366)
        {
            error = "The POC date range is limited to 366 days.";
            return false;
        }

        error = "";
        return true;
    }
}
