using System.Threading.RateLimiting;

namespace FinancialTransactionService.Presentation;

public sealed class AccountPinRateLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<Guid> _limiter = PartitionedRateLimiter.Create<
        Guid,
        Guid
    >(accountId =>
        RateLimitPartition.GetFixedWindowLimiter(
            accountId,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
            }
        )
    );

    public RateLimitLease Acquire(Guid accountId) => _limiter.AttemptAcquire(accountId);

    public void Dispose() => _limiter.Dispose();
}
