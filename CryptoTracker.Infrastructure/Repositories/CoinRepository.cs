using CryptoTracker.Application.Interfaces;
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
    public async Task<IReadOnlyList<Coin>> GetAllCoinsAsync(
    CancellationToken cancellationToken = default)
    {
        return await _dbContext.Coins
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }
}