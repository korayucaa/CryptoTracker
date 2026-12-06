
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Models;
using Microsoft.Extensions.Caching.Memory;
using System.Net.Http.Json;

namespace CryptoTracker.Infrastructure.Services
{
    public class BinanceCoinMarketDataService : ICoinMarketDataService
    {
        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _memoryCache;

        private const string CoinsCacheKey = "binance_coins";

        public BinanceCoinMarketDataService(
            HttpClient httpClient,
            IMemoryCache memoryCache)
        {
            _httpClient = httpClient;
            _memoryCache = memoryCache;
        }

        public async Task<IReadOnlyList<Coin>> GetCoinsAsync(
            CancellationToken cancellationToken = default)
        {
            var coins = await _memoryCache.GetOrCreateAsync<IReadOnlyList<Coin>>(
                CoinsCacheKey,
                async entry =>
                {
                    // Cache süresi: 5 saniye
                    entry.AbsoluteExpirationRelativeToNow =
                        TimeSpan.FromSeconds(5);

                    var response = await _httpClient.GetAsync(
                        "api/v3/ticker/24hr",
                        cancellationToken);

                    response.EnsureSuccessStatusCode();

                    var tickers = await response.Content
                        .ReadFromJsonAsync<List<BinanceTickerDto>>(
                            cancellationToken: cancellationToken);

                    if (tickers is null)
                    {
                        return Array.Empty<Coin>();
                    }

                    var result = tickers
                        .Where(ticker => ticker.Symbol.EndsWith("USDT"))
                        .Select(ticker => new Coin
                        {
                            Symbol = ticker.Symbol,
                            Name = ticker.Symbol.Replace("USDT", ""),
                            CurrentPrice = ticker.LastPrice,
                            PriceChange24h = ticker.PriceChangePercent,
                            Volume24h = ticker.QuoteVolume,
                            LastUpdated = DateTime.UtcNow
                        })
                        .ToList();

                    return result;
                });

            return coins ?? Array.Empty<Coin>();
        }
    }
}
