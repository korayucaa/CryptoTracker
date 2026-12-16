
using CryptoTracker.Api.Tests.Fakes;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using System.Collections.Concurrent;
using System.Net;

namespace CryptoTracker.Api.Tests;

public class BinanceCoinMarketDataServiceTests
{
    [Fact]
    public async Task GetCoinsAsync_WhenCalledTwice_UsesCachedData()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        var cache = new FakeDistributedCache();
        var service = CreateService(handler, cache);

        // Act
        var firstResult = await service.GetCoinsAsync();
        var secondResult = await service.GetCoinsAsync();

        // Assert
        Assert.Equal(1, handler.RequestCount);
        Assert.Single(firstResult);
        Assert.Single(secondResult);
        Assert.Equal(firstResult[0].CurrentPrice, secondResult[0].CurrentPrice);
    }

    [Fact]
    public async Task GetCoinsAsync_WhenRedisReadFails_FallsBackToBinance()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        var cache = new FakeDistributedCache
        {
            ThrowOnGet = true
        };

        var service = CreateService(handler, cache);

        // Act
        var result = await service.GetCoinsAsync();

        // Assert
        Assert.Equal(1, handler.RequestCount);
        Assert.Single(result);
    }

    [Fact]
    public async Task GetCoinsAsync_WhenRedisWriteFails_ReturnsBinanceData()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        var cache = new FakeDistributedCache
        {
            ThrowOnSet = true
        };

        var service = CreateService(handler, cache);

        // Act
        var result = await service.GetCoinsAsync();

        // Assert
        Assert.Equal(1, handler.RequestCount);
        Assert.Single(result);
        Assert.Equal("BTCUSDT", result[0].Symbol);
    }

    [Fact]
    public async Task GetCoinsAsync_WhenCalledConcurrently_SendsOnlyOneBinanceRequest()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler
        {
            DelayMilliseconds = 300
        };

        var cache = new FakeDistributedCache();
        var service = CreateService(handler, cache);

        // Act
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => service.GetCoinsAsync());

        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.Equal(1, handler.RequestCount);
        Assert.All(results, result => Assert.Single(result));
    }


    private static BinanceCoinMarketDataService CreateService(
        FakeHttpMessageHandler handler,
        FakeDistributedCache cache,
        FakeRedisLockService? lockService = null,
        RedisCircuitBreaker? circuitBreaker = null)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://test.example/")
        };

        return new BinanceCoinMarketDataService(
            httpClient,
            cache,
            lockService ?? new FakeRedisLockService(),
            NullLogger<BinanceCoinMarketDataService>.Instance,
            circuitBreaker ?? new RedisCircuitBreaker());
    }

    private class FakeHttpMessageHandler : HttpMessageHandler
    {
        private int _requestCount;

        public int RequestCount => _requestCount;


        public int DelayMilliseconds { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);

            if (DelayMilliseconds > 0)
            {
                await Task.Delay(DelayMilliseconds, cancellationToken);
            }

            var json = """
    [
        {
            "symbol": "BTCUSDT",
            "lastPrice": "95000.50",
            "priceChangePercent": "2.5",
            "quoteVolume": "1000000"
        }
    ]
    """;

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    json,
                    System.Text.Encoding.UTF8,
                    "application/json")
            };
        }

    }

    private class FakeDistributedCache : IDistributedCache
    {
        private readonly ConcurrentDictionary<string, byte[]> _cache = new();

        public bool ThrowOnGet { get; set; }
        public bool ThrowOnSet { get; set; }

        public byte[]? Get(string key)
        {
            return _cache.TryGetValue(key, out var value) ? value : null;
        }

        public Task<byte[]?> GetAsync(
            string key,
            CancellationToken token = default)
        {
            if (ThrowOnGet)
                throw new InvalidOperationException("Redis read failed.");

            return Task.FromResult(Get(key));
        }

        public void Set(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options)
        {
            if (ThrowOnSet)
                throw new InvalidOperationException("Redis write failed.");

            _cache[key] = value;
        }

        public Task SetAsync(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options,
            CancellationToken token = default)
        {
            if (ThrowOnSet)
                throw new InvalidOperationException("Redis write failed.");

            _cache[key] = value;
            return Task.CompletedTask;
        }

        public void Refresh(string key) { }

        public Task RefreshAsync(
            string key,
            CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        public void Remove(string key)
        {
            _cache.TryRemove(key, out _);
        }

        public Task RemoveAsync(
            string key,
            CancellationToken token = default)
        {
            _cache.TryRemove(key, out _);
            return Task.CompletedTask;
        }

    }
    [Fact]
    public async Task GetCoinsAsync_WhenRedisLockFails_FallsBackToBinance()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        var cache = new FakeDistributedCache();

        var lockService = new FakeRedisLockService
        {
            ThrowOnAcquire = true
        };

        var service = CreateService(handler, cache, lockService);

        // Act
        var coins = await service.GetCoinsAsync();

        // Assert
        Assert.NotEmpty(coins);
        Assert.Equal(1, handler.RequestCount);
    }


}
