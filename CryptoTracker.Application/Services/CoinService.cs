using CryptoTracker.Application.DTOs;
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Mappings;
using CryptoTracker.Application.Models;

namespace CryptoTracker.Application.Services
{
    public class CoinService : ICoinService
    {
        private readonly ICoinMarketDataService _coinMarketDataService;
        private readonly ICoinRepository _coinRepository;

        public CoinService(
            ICoinMarketDataService coinMarketDataService,
            ICoinRepository coinRepository)
        {
            _coinMarketDataService = coinMarketDataService;
            _coinRepository = coinRepository;
        }

        public async Task<PagedResponse<CoinResponseDto>> GetCoinsAsync(
            string? symbol,
            string? sortBy,
            bool descending,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var coins = await _coinMarketDataService.GetCoinsAsync(
                cancellationToken);
            // Binance verilerini PostgreSQL'e kaydet veya güncelle.
            await _coinRepository.UpsertCoinsAsync(coins, cancellationToken);

            // Sembol filtresi
            if (!string.IsNullOrWhiteSpace(symbol))
            {
                coins = coins
                    .Where(coin => coin.Symbol.Contains(
                        symbol,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // Sıralama
            if (sortBy?.Equals("priceChange", StringComparison.OrdinalIgnoreCase) == true)
            {
                coins = descending
                    ? coins.OrderByDescending(coin => coin.PriceChange24h).ToList()
                    : coins.OrderBy(coin => coin.PriceChange24h).ToList();
            }
            else if (sortBy?.Equals("volume", StringComparison.OrdinalIgnoreCase) == true)
            {
                coins = descending
                    ? coins.OrderByDescending(coin => coin.Volume24h).ToList()
                    : coins.OrderBy(coin => coin.Volume24h).ToList();
            }

            // Sayfalama parametreleri
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var totalCount = coins.Count;

            var totalPages = (int)Math.Ceiling(
                (double)totalCount / pageSize);

            var pagedCoins = coins
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(coin => coin.ToDto())
                .ToList();

            return new PagedResponse<CoinResponseDto>
            {
                Items = pagedCoins,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            };
        }
    }
}