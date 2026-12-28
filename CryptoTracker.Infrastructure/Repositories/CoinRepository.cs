
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Models;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CryptoTracker.Infrastructure.Repositories;

public class CoinRepository : ICoinRepository
{
    private readonly AppDbContext _dbContext;

    public CoinRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertCoinsAsync(
        IReadOnlyList<Coin> coins,
        CancellationToken cancellationToken = default)
    {
        var symbols = coins
            .Select(coin => coin.Symbol)
            .Distinct()
            .ToList();

        var existingCoins = await _dbContext.Coins
            .Where(coin => symbols.Contains(coin.Symbol))
            .ToDictionaryAsync(
                coin => coin.Symbol,
                cancellationToken);

        foreach (var coin in coins)
        {
            if (existingCoins.TryGetValue(coin.Symbol, out var existingCoin))
            {
                existingCoin.Name = coin.Name;
                existingCoin.CurrentPrice = coin.CurrentPrice;
                existingCoin.MarketCap = coin.MarketCap;
                existingCoin.Volume24h = coin.Volume24h;
                existingCoin.PriceChange24h = coin.PriceChange24h;
                existingCoin.LastUpdated = coin.LastUpdated;
            }
            else
            {
                _dbContext.Coins.Add(coin);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<CoinQueryResult> GetPagedCoinsAsync(
        string? symbol,
        string? sortBy,
        bool descending,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Başlangıç sorgusu: Verileri henüz veritabanından çekmiyoruz.
        IQueryable<Coin> query = _dbContext.Coins.AsNoTracking();

        // Sembol filtresi
        if (!string.IsNullOrWhiteSpace(symbol))
        {
            query = query.Where(coin =>
                EF.Functions.ILike(coin.Symbol, $"%{symbol}%"));
        }

        // Filtreleme sonrası toplam kayıt sayısı
        var totalCount = await query.CountAsync(cancellationToken);

        // Sıralama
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
            query = query.OrderBy(coin => coin.Id);
        }

        // Sayfalama
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new CoinQueryResult
        {
            Items = items,
            TotalCount = totalCount
        };
    }

    public async Task<Coin?> GetBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Coins
            .AsNoTracking()
            .FirstOrDefaultAsync(
                coin => EF.Functions.ILike(coin.Symbol, symbol),
                cancellationToken);
    }

    public async Task AddPriceHistoryAsync(
        IReadOnlyList<CoinPriceHistory> items,
        CancellationToken cancellationToken = default)
    {
        if (items.Count == 0)
            return;

        await _dbContext.CoinPriceHistories.AddRangeAsync(items, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CoinPriceHistory>> GetPriceHistoryAsync(
        string symbol,
        DateTime? from,
        DateTime? to,
        int limit,
        CancellationToken cancellationToken = default)
    {
        IQueryable<CoinPriceHistory> query = _dbContext.CoinPriceHistories
            .AsNoTracking()
            .Where(history => EF.Functions.ILike(history.Symbol, symbol));

        if (from.HasValue)
            query = query.Where(history => history.RecordedAt >= from.Value);

        if (to.HasValue)
            query = query.Where(history => history.RecordedAt <= to.Value);

        return await query
            .OrderByDescending(history => history.RecordedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
