using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Models;
using System.Net.Http.Json;

namespace CryptoTracker.Infrastructure.Services
{
    public class BinanceCoinMarketDataService : ICoinMarketDataService
    {
        private readonly HttpClient _httpClient;

        public BinanceCoinMarketDataService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IReadOnlyList<Coin>> GetCoinsAsync(
            CancellationToken cancellationToken = default)
        {
            var response = await _httpClient.GetAsync(
                "api/v3/ticker/24hr",
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var tickers = await response.Content.ReadFromJsonAsync<List<BinanceTickerDto>>(
                cancellationToken: cancellationToken);

            if (tickers is null)
            {
                return Array.Empty<Coin>();
            }

            var coins = tickers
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

            return coins;
        }
    }
}