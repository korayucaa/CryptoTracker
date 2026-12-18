
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using System.Net;

namespace CryptoTracker.Api.Tests;

[Collection("RedisRateLimiting")]
public class RedisRateLimitingHttpTests :
    IClassFixture<RedisRateLimitingWebApplicationFactory>,
    IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly RedisRateLimitingWebApplicationFactory _factory;
    private ConnectionMultiplexer? _redis;

    public RedisRateLimitingHttpTests(
    RedisRateLimitingWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        var apiRedis = _factory.Services
            .GetRequiredService<IConnectionMultiplexer>();

        Console.WriteLine(
            $"API Redis Configuration: {apiRedis.Configuration}");

        Console.WriteLine(
            $"API Redis Database: {apiRedis.GetDatabase().Database}");

        var configuration = _factory.Services
            .GetRequiredService<IConfiguration>();

        Console.WriteLine(
            $"Configured Redis: {configuration.GetConnectionString("Redis")}");

        Console.WriteLine(
            $"Rate Limiting Enabled: {configuration.GetValue<bool>("RateLimiting:Enabled")}");

        _redis = await ConnectionMultiplexer.ConnectAsync(
            "localhost:6379,defaultDatabase=1,abortConnect=false");

        await ClearRateLimitKeysAsync();
    }

    public async Task DisposeAsync()
    {
        if (_redis is not null)
        {
            await ClearRateLimitKeysAsync();
            await _redis.DisposeAsync();
        }

        _client.Dispose();
    }

    [Fact]
    public async Task GetCoins_WhenRequestLimitExceeded_Returns429()
    {
        var statuses = new List<HttpStatusCode>();
        string? firstResponseBody = null;

        for (var i = 0; i < 61; i++)
        {
            using var response = await _client.GetAsync(
                "/api/Coins?page=1&pageSize=5");

            statuses.Add(response.StatusCode);

            if (i == 0)
            {
                firstResponseBody = await response.Content.ReadAsStringAsync();

                Console.WriteLine(
                    $"İlk isteğin HTTP kodu: {(int)response.StatusCode}");

                Console.WriteLine(
                    $"İlk isteğin cevabı: {firstResponseBody}");

                Console.WriteLine(
                    $"Rate limit header: {response.Headers}");
            }
        }

        var summary = statuses
            .GroupBy(status => status)
            .Select(group => $"{(int)group.Key}: {group.Count()}");

        Assert.True(
            statuses.Count(status => status == HttpStatusCode.OK) == 60,
            $"HTTP durum kodları: {string.Join(", ", summary)}. " +
            $"İlk cevap: {firstResponseBody}");

        Assert.Equal(
            1,
            statuses.Count(status => status == HttpStatusCode.TooManyRequests));

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            statuses[60]);
    }

    private async Task ClearRateLimitKeysAsync()
    {
        if (_redis is null)
            return;

        var database = _redis.GetDatabase(1);
        var deletedCount = 0;

        foreach (var endpoint in _redis.GetEndPoints())
        {
            var server = _redis.GetServer(endpoint);

            if (!server.IsConnected)
                continue;

            var keys = server.Keys(
                database: 1,
                pattern: "CryptoTracker:rate-limit:*")
                .ToList();

            Console.WriteLine($"Temizlik öncesi DB 1 anahtar sayısı: {keys.Count}");

            foreach (var key in keys)
            {
                var value = await database.StringGetAsync(key);

                Console.WriteLine($"Siliniyor: {key}, mevcut değer: {value}");

                if (await database.KeyDeleteAsync(key))
                    deletedCount++;
            }
        }

        Console.WriteLine($"Silinen anahtar sayısı: {deletedCount}");

        var remainingKeys = new List<string>();

        foreach (var endpoint in _redis.GetEndPoints())
        {
            var server = _redis.GetServer(endpoint);

            if (!server.IsConnected)
                continue;

            remainingKeys.AddRange(
                server.Keys(
                    database: 1,
                    pattern: "CryptoTracker:rate-limit:*")
                .Select(key => key.ToString()));
        }

        Console.WriteLine(
            $"Temizlik sonrası DB 1 anahtar sayısı: {remainingKeys.Count}");
    }
}

[CollectionDefinition("RedisRateLimiting", DisableParallelization = true)]
public class RedisRateLimitingCollection
{
}
