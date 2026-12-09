
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Interfaces;

public interface ICoinRepository
{
    Task UpsertCoinsAsync(
        IReadOnlyList<Coin> coins,
        CancellationToken cancellationToken = default);
}
