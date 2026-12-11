
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;
using System.Net.Http;

namespace CryptoTracker.Api.Tests.Fakes;

public class FakeCoinMarketDataService : ICoinMarketDataService
{
    public bool ShouldThrowException { get; set; }

    public Task<IReadOnlyList<Coin>> GetCoinsAsync(
        CancellationToken cancellationToken = default)
    {
        if (ShouldThrowException)
        {
            return Task.FromException<IReadOnlyList<Coin>>(
                new HttpRequestException("Test amaçlı Binance bağlantı hatası."));
        }

        IReadOnlyList<Coin> coins = new List<Coin>
        {
            new Coin
            {
                Symbol = "BTCUSDT",
                Name = "BTC",
                CurrentPrice = 95000m,
                PriceChange24h = 2.5m,
                Volume24h = 1000000m,
                LastUpdated = DateTime.UtcNow
            },
            new Coin
            {
                Symbol = "ETHUSDT",
                Name = "ETH",
                CurrentPrice = 3500m,
                PriceChange24h = -1.2m,
                Volume24h = 500000m,
                LastUpdated = DateTime.UtcNow
            },
            new Coin
            {
                Symbol = "BNBUSDT",
                Name = "BNB",
                CurrentPrice = 600m,
                PriceChange24h = 4.1m,
                Volume24h = 250000m,
                LastUpdated = DateTime.UtcNow
            }
        };

        return Task.FromResult(coins);
    }
}
