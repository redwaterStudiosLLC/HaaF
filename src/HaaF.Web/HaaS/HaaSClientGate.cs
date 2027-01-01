using System.Threading.RateLimiting;

namespace HaaF.Web.HaaS;

public sealed class HaaSClientGate : IDisposable
{
    private readonly FixedWindowRateLimiter _requests = new(new FixedWindowRateLimiterOptions
    {
        PermitLimit = 20,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
        AutoReplenishment = true
    });
    private readonly ConcurrencyLimiter _concurrency = new(new ConcurrencyLimiterOptions
    {
        PermitLimit = 3,
        QueueLimit = 0
    });

    public async ValueTask<IDisposable?> TryAcquireAsync(CancellationToken cancellationToken)
    {
        var rateLease = await _requests.AcquireAsync(1, cancellationToken);
        if (!rateLease.IsAcquired)
        {
            rateLease.Dispose();
            return null;
        }

        var concurrencyLease = await _concurrency.AcquireAsync(1, cancellationToken);
        if (!concurrencyLease.IsAcquired)
        {
            rateLease.Dispose();
            concurrencyLease.Dispose();
            return null;
        }

        return new CompositeLease(rateLease, concurrencyLease);
    }

    public void Dispose()
    {
        _requests.Dispose();
        _concurrency.Dispose();
    }

    private sealed class CompositeLease(RateLimitLease rate, RateLimitLease concurrency) : IDisposable
    {
        public void Dispose()
        {
            concurrency.Dispose();
            rate.Dispose();
        }
    }
}
