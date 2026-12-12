
using CryptoTracker.Application.DTOs;
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Mappings;
using CryptoTracker.Application.Models;
using Microsoft.Extensions.Logging;

namespace CryptoTracker.Application.Services;

public class CoinService : ICoinService
{
    private readonly ICoinRepository _coinRepository;
    private readonly ILogger<CoinService> _logger;

    public CoinService(
        ICoinRepository coinRepository,
        ILogger<CoinService> logger)
    {
        _coinRepository = coinRepository;
        _logger = logger;
    }

    public async Task<PagedResponse<CoinResponseDto>> GetCoinsAsync(
        string? symbol,
        string? sortBy,
        bool descending,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Sayfalama parametrelerini doğrula.
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Filtreleme, sıralama ve sayfalama Repository'de yapılır.
        var result = await _coinRepository.GetPagedCoinsAsync(
            symbol,
            sortBy,
            descending,
            page,
            pageSize,
            cancellationToken);

        _logger.LogInformation(
            "PostgreSQL üzerinden {CoinCount} coin verisi alındı.",
            result.TotalCount);

        // Entity nesnelerini DTO'ya dönüştür.
        var items = result.Items
            .Select(coin => coin.ToDto())
            .ToList();

        var totalPages = (int)Math.Ceiling(
            (double)result.TotalCount / pageSize);

        return new PagedResponse<CoinResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = result.TotalCount,
            TotalPages = totalPages
        };
    }
}
