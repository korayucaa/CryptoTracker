
using System.Net;
using CryptoTracker.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace CryptoTracker.Api.Tests;

public class BinanceCoinMarketDataServiceTests
{
    [Fact]
    public async Task GetCoinsAsync_WhenCalledTwice_UsesCachedData()
    {
        // Arrange: Sahte HTTP yanıtı ve istek sayacı
        var handler = new FakeHttpMessageHandler();
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://test.example/")
        };

        using var memoryCache = new MemoryCache(new MemoryCacheOptions());

        var service = new BinanceCoinMarketDataService(
            httpClient,
            memoryCache,
            NullLogger<BinanceCoinMarketDataService>.Instance);

        // Act: Servisi iki kez çağır
        var firstResult = await service.GetCoinsAsync();
        var secondResult = await service.GetCoinsAsync();

        // Assert: İkinci çağrıda yeni HTTP isteği yapılmamalı
        Assert.Equal(1, handler.RequestCount);
        Assert.Single(firstResult);
        Assert.Single(secondResult);
        Assert.Equal(
            firstResult[0].CurrentPrice,
            secondResult[0].CurrentPrice);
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
}
