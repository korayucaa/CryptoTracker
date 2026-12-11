
using CryptoTracker.Application.DTOs;
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Mappings;
using CryptoTracker.Application.Models;
using CryptoTracker.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Net.Http;

namespace CryptoTracker.Application.Services
{
    public class CoinService : ICoinService
    {
        private readonly ICoinMarketDataService _coinMarketDataService;
        private readonly ICoinRepository _coinRepository;
        private readonly ILogger<CoinService> _logger;

        public CoinService(
            ICoinMarketDataService coinMarketDataService,
            ICoinRepository coinRepository,
            ILogger<CoinService> logger)
        {
            _coinMarketDataService = coinMarketDataService;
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
            IReadOnlyList<Coin> coins;

            try
            {
                _logger.LogInformation(
                    "Binance API üzerinden güncel coin verileri alınıyor.");

                coins = await _coinMarketDataService.GetCoinsAsync(
                    cancellationToken);

                await _coinRepository.UpsertCoinsAsync(
                    coins,
                    cancellationToken);

                _logger.LogInformation(
                    "Binance üzerinden {CoinCount} coin alındı ve PostgreSQL'e kaydedildi.",
                    coins.Count);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Binance API bağlantısı başarısız. PostgreSQL yedek verileri kullanılacak.");

                coins = await _coinRepository.GetAllCoinsAsync(
                    cancellationToken);
            }
            catch (TaskCanceledException ex)
                when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    ex,
                    "Binance API isteği zaman aşımına uğradı. PostgreSQL yedek verileri kullanılacak.");

                coins = await _coinRepository.GetAllCoinsAsync(
                    cancellationToken);
            }

            _logger.LogInformation(
                "İşlem için {CoinCount} coin verisi hazır.",
                coins.Count);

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
