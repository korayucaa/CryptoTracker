
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Models;
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Api.Tests.Fakes;

public class FakeCoinRepository : ICoinRepository
{
    private readonly List<Coin> _coins =
    [
        new Coin
        {
            Symbol = "BTCUSDT",
            Name = "Bitcoin",
            CurrentPrice = 95000m,
            PriceChange24h = 2.5m,
            Volume24h = 1000000m
        },
        new Coin
        {
            Symbol = "ETHUSDT",
            Name = "Ethereum",
            CurrentPrice = 3500m,
            PriceChange24h = -1.2m,
            Volume24h = 500000m
        },
        new Coin
        {
            Symbol = "BNBUSDT",
            Name = "BNB",
            CurrentPrice = 600m,
            PriceChange24h = 4.1m,
            Volume24h = 250000m
        }
    ];

    public Task UpsertCoinsAsync(
        IReadOnlyList<Coin> coins,
        CancellationToken cancellationToken = default)
    {
        foreach (var coin in coins)
        {
            var existingCoin = _coins.FirstOrDefault(
                item => item.Symbol == coin.Symbol);

            if (existingCoin is null)
            {
                _coins.Add(coin);
                continue;
            }

            existingCoin.Name = coin.Name;
            existingCoin.CurrentPrice = coin.CurrentPrice;
            existingCoin.PriceChange24h = coin.PriceChange24h;
            existingCoin.Volume24h = coin.Volume24h;
        }

        return Task.CompletedTask;
    }

    public Task<CoinQueryResult> GetPagedCoinsAsync(
        string? symbol,
        string? sortBy,
        bool descending,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Coin> query = _coins;

        if (!string.IsNullOrWhiteSpace(symbol))
        {
            query = query.Where(coin =>
                coin.Symbol.Contains(
                    symbol,
                    StringComparison.OrdinalIgnoreCase));
        }

        if (sortBy?.Equals(
            "priceChange",
            StringComparison.OrdinalIgnoreCase) == true)
        {
            query = descending
                ? query.OrderByDescending(coin => coin.PriceChange24h)
                : query.OrderBy(coin => coin.PriceChange24h);
        }
        else if (sortBy?.Equals(
            "volume",
            StringComparison.OrdinalIgnoreCase) == true)
        {
            query = descending
                ? query.OrderByDescending(coin => coin.Volume24h)
                : query.OrderBy(coin => coin.Volume24h);
        }
        else
        {
            // Varsayılan olarak eklenme sırasını koru.
        }

        var totalCount = query.Count();

        var items = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult(new CoinQueryResult
        {
            Items = items,
            TotalCount = totalCount
        });
    }

    public Task<Coin?> GetBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var coin = _coins.FirstOrDefault(item =>
            item.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(coin);
    }

    public Task AddPriceHistoryAsync(
        IReadOnlyList<CoinPriceHistory> items,
        CancellationToken cancellationToken = default)
    {
        _history.AddRange(items);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CoinPriceHistory>> GetPriceHistoryAsync(
        string symbol,
        DateTime? from,
        DateTime? to,
        int limit,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<CoinPriceHistory> query = _history.Where(item =>
            item.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));

        if (from.HasValue)
            query = query.Where(item => item.RecordedAt >= from.Value);

        if (to.HasValue)
            query = query.Where(item => item.RecordedAt <= to.Value);

        var items = query
            .OrderByDescending(item => item.RecordedAt)
            .Take(limit)
            .ToList();

        return Task.FromResult<IReadOnlyList<CoinPriceHistory>>(items);
    }

    private readonly List<CoinPriceHistory> _history =
    [
        new CoinPriceHistory
        {
            Symbol = "BTCUSDT",
            Price = 94000m,
            Volume24h = 900000m,
            PriceChange24h = 1.2m,
            RecordedAt = DateTime.UtcNow.AddMinutes(-10)
        },
        new CoinPriceHistory
        {
            Symbol = "BTCUSDT",
            Price = 95000m,
            Volume24h = 1000000m,
            PriceChange24h = 2.5m,
            RecordedAt = DateTime.UtcNow.AddMinutes(-1)
        }
    ];
}
