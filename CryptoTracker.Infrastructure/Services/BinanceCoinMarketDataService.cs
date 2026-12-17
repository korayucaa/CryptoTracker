
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Models;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;
using StackExchange.Redis;

namespace CryptoTracker.Infrastructure.Services
{
    public class BinanceCoinMarketDataService : ICoinMarketDataService
    {
        private readonly HttpClient _httpClient;
        private readonly IDistributedCache _distributedCache;
        private readonly IRedisLockService _redisLockService;
        private readonly ILogger<BinanceCoinMarketDataService> _logger;
        private readonly RedisCircuitBreaker _redisCircuitBreaker;
        private const string CoinsCacheKey = "binance_coins";
        private const string CoinsLockKey = "CryptoTracker:lock:binance_coins";

        private static readonly SemaphoreSlim _cacheLock = new(1, 1);

        private static readonly TimeSpan RedisLockExpiry =
            TimeSpan.FromMinutes(2);

        private static readonly TimeSpan LockRetryDelay =
            TimeSpan.FromMilliseconds(200);

        private const int MaxLockAttempts = 150;

        public BinanceCoinMarketDataService(
            HttpClient httpClient,
            IDistributedCache distributedCache,
            IRedisLockService redisLockService,
            ILogger<BinanceCoinMarketDataService> logger,
            RedisCircuitBreaker redisCircuitBreaker)
        {
            _httpClient = httpClient;
            _distributedCache = distributedCache;
            _redisLockService = redisLockService;
            _logger = logger;
            _redisCircuitBreaker = redisCircuitBreaker;
        }


        public async Task<IReadOnlyList<Coin>> GetCoinsAsync(
            CancellationToken cancellationToken = default)
        {
            _logger.LogDebug("GetCoinsAsync metodu çalıştırıldı.");

            if (!_redisCircuitBreaker.TryEnter(out var isHalfOpenProbe))
            {
                _logger.LogWarning(
                    "Redis Circuit Breaker açık veya başka bir Half-Open denemesi devam ediyor. Redis atlanarak Binance API kullanılacak.");

                return await FetchAndCacheCoinsAsync(
                    cancellationToken,
                    writeToCache: false);
            }

            try
            {
                var cachedCoins = await TryGetCachedCoinsAsync(
                    cancellationToken,
                    isHalfOpenProbe);

                if (_redisCircuitBreaker.State == CircuitState.Open)
                {
                    return await FetchAndCacheCoinsAsync(
                        cancellationToken,
                        writeToCache: false);
                }

                if (cachedCoins is not null)
                {
                    return cachedCoins;
                }

                await _cacheLock.WaitAsync(cancellationToken);

                try
                {
                    cachedCoins = await TryGetCachedCoinsAsync(cancellationToken);

                    if (_redisCircuitBreaker.State == CircuitState.Open)
                    {
                        return await FetchAndCacheCoinsAsync(
                            cancellationToken,
                            writeToCache: false);
                    }

                    if (cachedCoins is not null)
                    {
                        return cachedCoins;
                    }

                    var lockValue = Guid.NewGuid().ToString("N");
                    var lockAcquired = false;

                    try
                    {
                        for (var attempt = 0; attempt < MaxLockAttempts; attempt++)
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            cachedCoins = await TryGetCachedCoinsAsync(cancellationToken);

                            if (_redisCircuitBreaker.State == CircuitState.Open)
                            {
                                return await FetchAndCacheCoinsAsync(
                                    cancellationToken,
                                    writeToCache: false);
                            }

                            if (cachedCoins is not null)
                            {
                                return cachedCoins;
                            }

                            lockAcquired = await _redisLockService.AcquireLockAsync(
                                CoinsLockKey,
                                lockValue,
                                RedisLockExpiry,
                                cancellationToken);

                            if (lockAcquired)
                            {
                                _logger.LogInformation(
                                    "Redis dağıtık kilidi başarıyla alındı.");

                                break;
                            }

                            await Task.Delay(LockRetryDelay, cancellationToken);
                        }

                        if (!lockAcquired)
                        {
                            throw new TimeoutException(
                                "Redis dağıtık kilidi belirtilen süre içerisinde alınamadı.");
                        }

                        cachedCoins = await TryGetCachedCoinsAsync(cancellationToken);

                        if (_redisCircuitBreaker.State == CircuitState.Open)
                        {
                            return await FetchAndCacheCoinsAsync(
                                cancellationToken,
                                writeToCache: false);
                        }

                        if (cachedCoins is not null)
                        {
                            return cachedCoins;
                        }

                        _logger.LogInformation(
                            "Redis kilidi alındı. Binance API isteği başlatılıyor.");

                        return await FetchAndCacheCoinsAsync(cancellationToken);
                    }
                    catch (RedisException ex)
                    {
                        _redisCircuitBreaker.MarkUnavailable();

                        _logger.LogWarning(
                            ex,
                            "Redis dağıtık kilidi kullanılamıyor. Circuit Breaker açıldı. Binance API kullanılacak.");

                        return await FetchAndCacheCoinsAsync(
                            cancellationToken,
                            writeToCache: false);
                    }
                    finally
                    {
                        if (lockAcquired)
                        {
                            try
                            {
                                await _redisLockService.ReleaseLockAsync(
                                    CoinsLockKey,
                                    lockValue,
                                    cancellationToken);

                                _logger.LogInformation(
                                    "Redis dağıtık kilidi serbest bırakıldı.");
                            }
                            catch (Exception ex)
                            {
                                _redisCircuitBreaker.MarkUnavailable();

                                _logger.LogWarning(
                                    ex,
                                    "Redis dağıtık kilidi serbest bırakılamadı. Kilit süresi dolduğunda otomatik sona erecek.");
                            }
                        }
                    }
                }
                finally
                {
                    _cacheLock.Release();
                }
            }
            finally
            {
                if (isHalfOpenProbe)
                {
                    _redisCircuitBreaker.ReleaseProbe();
                }
            }
        }


        private async Task<IReadOnlyList<Coin>> FetchAndCacheCoinsAsync(
            CancellationToken cancellationToken,
            bool writeToCache = true)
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
                _logger.LogWarning("Binance API boş veya null veri döndürdü.");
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

            if (!writeToCache)
            {
                _logger.LogInformation(
                    "Redis cache yazma işlemi atlandı. Binance verisi doğrudan döndürülüyor.");

                return coins;
            }

            try
            {
                var json = JsonSerializer.Serialize(coins);

                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(15)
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
                _redisCircuitBreaker.MarkUnavailable();

                _logger.LogWarning(
                    ex,
                    "Coin verileri Redis önbelleğine kaydedilemedi. Circuit Breaker açıldı.");
            }

            return coins;
        }


        private async Task<IReadOnlyList<Coin>?> TryGetCachedCoinsAsync(
            CancellationToken cancellationToken,
            bool isHalfOpenProbe = false)
        {
            try
            {
                var cachedJson = await _distributedCache.GetStringAsync(
                    CoinsCacheKey,
                    cancellationToken);

                if (isHalfOpenProbe)
                {
                    _redisCircuitBreaker.MarkAvailable();

                    _logger.LogInformation(
                        "Redis Half-Open bağlantı testi başarılı. Circuit Breaker kapatıldı.");
                }

                if (string.IsNullOrEmpty(cachedJson))
                {
                    return null;
                }

                var cachedCoins =
                    JsonSerializer.Deserialize<List<Coin>>(cachedJson);

                if (cachedCoins is null)
                {
                    return null;
                }

                _logger.LogInformation(
                    "Coin verileri Redis önbelleğinden alındı. Coin sayısı: {CoinCount}",
                    cachedCoins.Count);

                return cachedCoins;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _redisCircuitBreaker.MarkUnavailable();

                _logger.LogWarning(
                    ex,
                    "Redis önbelleğinden veri okunamadı. Circuit Breaker açıldı.");

                return null;
            }
        }

    }
}
