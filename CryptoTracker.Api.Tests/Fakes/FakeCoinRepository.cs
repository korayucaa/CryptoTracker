
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Api.Tests.Fakes;

public class FakeCoinRepository : ICoinRepository
{
    private readonly List<Coin> _coins = new()
    {
        new Coin
        {
            Symbol = "BTCUSDT",
            Name = "BTC",
            CurrentPrice = 90000m,
            PriceChange24h = 1.5m,
            Volume24h = 800000m,
            LastUpdated = DateTime.UtcNow
        }
    };

    public Task UpsertCoinsAsync(
        IReadOnlyList<Coin> coins,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (var coin in coins)
        {
            var existingCoin = _coins.FirstOrDefault(
                item => item.Symbol == coin.Symbol);

            if (existingCoin is null)
            {
                _coins.Add(coin);
            }
            else
            {
                existingCoin.Name = coin.Name;
                existingCoin.CurrentPrice = coin.CurrentPrice;
                existingCoin.MarketCap = coin.MarketCap;
                existingCoin.Volume24h = coin.Volume24h;
                existingCoin.PriceChange24h = coin.PriceChange24h;
                existingCoin.LastUpdated = coin.LastUpdated;
            }
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Coin>> GetAllCoinsAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<Coin> result = _coins.ToList();

        return Task.FromResult(result);
    }
}
