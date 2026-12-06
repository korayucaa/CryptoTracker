
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace CryptoTracker.Infrastructure.Services
{
    public class BinanceCoinMarketDataService : ICoinMarketDataService
    {
        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<BinanceCoinMarketDataService> _logger;
        private const string CoinsCacheKey = "binance_coins";

        public BinanceCoinMarketDataService(
             HttpClient httpClient,
             IMemoryCache memoryCache,
             ILogger<BinanceCoinMarketDataService> logger)
                {
                    _httpClient = httpClient;
                    _memoryCache = memoryCache;
                    _logger = logger;
                }

        public async Task<IReadOnlyList<Coin>> GetCoinsAsync(
            CancellationToken cancellationToken = default)
        {
            _logger.LogDebug("GetCoinsAsync metodu çalıştırıldı.");
            _logger.LogDebug("Coin verileri için önbellek kontrol ediliyor.");

            var coins = await _memoryCache.GetOrCreateAsync<IReadOnlyList<Coin>>(
                            CoinsCacheKey,
                async entry =>
                {
                    _logger.LogInformation("Önbellekte veri bulunamadı. Binance API'sine istek gönderiliyor.");
                    // Cache süresi: 5 saniye
                    entry.AbsoluteExpirationRelativeToNow =
                        TimeSpan.FromSeconds(5);
                    _logger.LogInformation("Binance API isteği başlatıldı.");

                    try
                    {
                        var response = await _httpClient.GetAsync(
                            "api/v3/ticker/24hr",
                            cancellationToken);

                        response.EnsureSuccessStatusCode();

                        _logger.LogInformation(
                            "Binance API isteği başarılı. HTTP Status: {StatusCode}",
                            response.StatusCode);

                        var tickers = await response.Content
                            .ReadFromJsonAsync<List<BinanceTickerDto>>(
                                cancellationToken: cancellationToken);

                        if (tickers is null)
                        {
                            _logger.LogWarning(
                                "Binance API boş veya null veri döndürdü.");

                            return Array.Empty<Coin>();
                        }

                        var result = tickers
                            .Where(ticker => ticker.Symbol.EndsWith("USDT"))
                            .Select(ticker => new Coin
                            {
                                Symbol = ticker.Symbol,
                                Name = ticker.Symbol.Replace("USDT", ""),
                                CurrentPrice = ticker.LastPrice,
                                PriceChange24h = ticker.PriceChangePercent,
                                Volume24h = ticker.QuoteVolume,
                                LastUpdated = DateTime.UtcNow
                            })
                            .ToList();

                        _logger.LogInformation(
                            "Binance API üzerinden {CoinCount} adet coin verisi alındı.",
                            result.Count);

                        return result;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(
                            ex,
                            "Binance API üzerinden coin verileri alınırken hata oluştu.");

                        throw;
                    }

                });

            return coins ?? Array.Empty<Coin>();
        }
    }
}
