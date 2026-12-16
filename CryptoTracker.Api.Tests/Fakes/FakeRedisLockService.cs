
using CryptoTracker.Application.Interfaces;
using StackExchange.Redis;

namespace CryptoTracker.Api.Tests.Fakes;

public class FakeRedisLockService : IRedisLockService
{
    public bool ThrowOnAcquire { get; set; }

    public Task<bool> AcquireLockAsync(
        string key,
        string lockValue,
        TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (ThrowOnAcquire)
        {
            throw new RedisException(
     "Redis bağlantısı test amacıyla kesildi.");
        }

        return Task.FromResult(true);
    }

    public Task ReleaseLockAsync(
        string key,
        string lockValue,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
