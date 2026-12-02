using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Interfaces
{
    public interface ICoinMarketDataService
    {
        Task<IReadOnlyList<Coin>> GetCoinsAsync(
            CancellationToken cancellationToken = default);
    }
}