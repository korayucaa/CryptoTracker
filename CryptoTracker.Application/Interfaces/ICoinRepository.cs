
using CryptoTracker.Application.Models;
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Interfaces;

public interface ICoinRepository
{
    Task UpsertCoinsAsync(
        IReadOnlyList<Coin> coins,
        CancellationToken cancellationToken = default);

    Task<CoinQueryResult> GetPagedCoinsAsync(
        string? symbol,
        string? sortBy,
        bool descending,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Coin?> GetBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default);

    Task AddPriceHistoryAsync(
        IReadOnlyList<CoinPriceHistory> items,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CoinPriceHistory>> GetPriceHistoryAsync(
        string symbol,
        DateTime? from,
        DateTime? to,
        int limit,
        CancellationToken cancellationToken = default);
}
