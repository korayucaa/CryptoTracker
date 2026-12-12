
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
}
