
namespace CryptoTracker.Application.Interfaces;

public interface IRedisLockService
{
    Task<bool> AcquireLockAsync(
        string key,
        string lockValue,
        TimeSpan expiry,
        CancellationToken cancellationToken = default);

    Task ReleaseLockAsync(
        string key,
        string lockValue,
        CancellationToken cancellationToken = default);
}
