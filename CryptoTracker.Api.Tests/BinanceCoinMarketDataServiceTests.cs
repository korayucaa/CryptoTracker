
using System.Collections.Concurrent;
using System.Net;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;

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

    private static BinanceCoinMarketDataService CreateService(
        FakeHttpMessageHandler handler,
        FakeDistributedCache cache)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://test.example/")
        };

        return new BinanceCoinMarketDataService(
            httpClient,
            cache,
            NullLogger<BinanceCoinMarketDataService>.Instance);
    }

    private class FakeHttpMessageHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;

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

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    json,
                    System.Text.Encoding.UTF8,
                    "application/json")
            };

            return Task.FromResult(response);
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
}
