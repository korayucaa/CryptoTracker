
using CryptoTracker.Application.Interfaces;
using StackExchange.Redis;

namespace CryptoTracker.Infrastructure.Services;

public class RedisLockService : IRedisLockService
{
    private readonly IConnectionMultiplexer _redis;

    public RedisLockService(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<bool> AcquireLockAsync(
        string key,
        string lockValue,
        TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        var database = _redis.GetDatabase();

        return await database.StringSetAsync(
            key,
            lockValue,
            expiry,
            When.NotExists);
    }

    public async Task ReleaseLockAsync(
        string key,
        string lockValue,
        CancellationToken cancellationToken = default)
    {
        var database = _redis.GetDatabase();

        const string script = """
            if redis.call('GET', KEYS[1]) == ARGV[1] then
                return redis.call('DEL', KEYS[1])
            else
                return 0
            end
            """;

        await database.ScriptEvaluateAsync(
            script,
            new RedisKey[] { key },
            new RedisValue[] { lockValue });
    }
}
