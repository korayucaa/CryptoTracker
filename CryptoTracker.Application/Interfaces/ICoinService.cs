using CryptoTracker.Application.DTOs;
using CryptoTracker.Application.Models;

namespace CryptoTracker.Application.Interfaces
{
    public interface ICoinService
    {
        Task<PagedResponse<CoinResponseDto>> GetCoinsAsync(
            string? symbol,
            string? sortBy,
            bool descending,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);
    }
}