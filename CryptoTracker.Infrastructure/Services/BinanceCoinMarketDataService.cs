
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Models;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace CryptoTracker.Infrastructure.Services
{
    public class BinanceCoinMarketDataService : ICoinMarketDataService
    {
        private readonly HttpClient _httpClient;
        private readonly IDistributedCache _distributedCache;
        private readonly ILogger<BinanceCoinMarketDataService> _logger;

        private const string CoinsCacheKey = "binance_coins";

        public BinanceCoinMarketDataService(
            HttpClient httpClient,
            IDistributedCache distributedCache,
            ILogger<BinanceCoinMarketDataService> logger)
        {
            _httpClient = httpClient;
            _distributedCache = distributedCache;
            _logger = logger;
        }

        public async Task<IReadOnlyList<Coin>> GetCoinsAsync(
            CancellationToken cancellationToken = default)
        {
            _logger.LogDebug("GetCoinsAsync metodu çalıştırıldı.");
            _logger.LogDebug("Redis önbelleği kontrol ediliyor.");

            // 1. Önce Redis'ten veri okumayı dene.
            try
            {
                var cachedJson = await _distributedCache.GetStringAsync(
                    CoinsCacheKey,
                    cancellationToken);

                if (!string.IsNullOrEmpty(cachedJson))
                {
                    var cachedCoins =
                        JsonSerializer.Deserialize<List<Coin>>(cachedJson);

                    if (cachedCoins is not null)
                    {
                        _logger.LogInformation(
                            "Coin verileri Redis önbelleğinden alındı. Coin sayısı: {CoinCount}",
                            cachedCoins.Count);

                        return cachedCoins;
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(
                    ex,
                    "Redis önbelleğinden veri okunamadı. Binance API'sine geçiliyor.");
            }

            // 2. Redis'te veri yoksa Binance API'sine istek gönder.
            _logger.LogInformation(
                "Redis önbelleğinde veri bulunamadı. Binance API'sine istek gönderiliyor.");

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

                var coins = tickers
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
                    coins.Count);

                // 3. Alınan veriyi JSON'a çevirip Redis'e kaydet.
                try
                {
                    var json = JsonSerializer.Serialize(coins);

                    var cacheOptions = new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow =
                            TimeSpan.FromSeconds(15)
                    };

                    await _distributedCache.SetStringAsync(
                        CoinsCacheKey,
                        json,
                        cacheOptions,
                        cancellationToken);

                    _logger.LogInformation(
                        "Coin verileri Redis önbelleğine kaydedildi.");
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(
                        ex,
                        "Coin verileri Redis önbelleğine kaydedilemedi.");
                }

                return coins;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Binance API üzerinden coin verileri alınırken hata oluştu.");

                throw;
            }
        }
    }
}
