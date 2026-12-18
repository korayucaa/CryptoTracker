
using StackExchange.Redis;

namespace CryptoTracker.Api.Tests;

public class RedisRateLimitingTests
{
    [Fact]
    public async Task Redis_Should_Increment_RateLimit_Counter()
    {
        // Arrange
        using var redis = await ConnectionMultiplexer.ConnectAsync(
            "localhost:6379,abortConnect=false");

        var database = redis.GetDatabase();

        var key = $"CryptoTracker:rate-limit-test:{Guid.NewGuid()}";

        try
        {
            // Act
            var firstRequest = await database.StringIncrementAsync(key);
            var secondRequest = await database.StringIncrementAsync(key);
            var thirdRequest = await database.StringIncrementAsync(key);

            // Assert
            Assert.Equal(1, firstRequest);
            Assert.Equal(2, secondRequest);
            Assert.Equal(3, thirdRequest);
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [Fact]
    public async Task Redis_Should_Set_Expiration_On_First_Request()
    {
        using var redis = await ConnectionMultiplexer.ConnectAsync(
            "localhost:6379,abortConnect=false");

        var database = redis.GetDatabase();
        var key = $"CryptoTracker:rate-limit-test:{Guid.NewGuid()}";

        try
        {
            await database.StringIncrementAsync(key);
            await database.KeyExpireAsync(key, TimeSpan.FromSeconds(60));

            var ttl = await database.KeyTimeToLiveAsync(key);

            Assert.NotNull(ttl);
            Assert.True(ttl.Value.TotalSeconds > 0);
            Assert.True(ttl.Value.TotalSeconds <= 60);
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [Fact]
    public async Task Redis_Should_Not_Reset_Expiration_On_Subsequent_Requests()
    {
        using var redis = await ConnectionMultiplexer.ConnectAsync(
            "localhost:6379,abortConnect=false");

        var database = redis.GetDatabase();
        var key = $"CryptoTracker:rate-limit-test:{Guid.NewGuid()}";

        try
        {
            await database.StringIncrementAsync(key);
            await database.KeyExpireAsync(key, TimeSpan.FromSeconds(60));

            var firstTtl = await database.KeyTimeToLiveAsync(key);

            await Task.Delay(1500);

            await database.StringIncrementAsync(key);

            var secondTtl = await database.KeyTimeToLiveAsync(key);

            Assert.NotNull(firstTtl);
            Assert.NotNull(secondTtl);

            Assert.True(secondTtl.Value < firstTtl.Value);
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

}
