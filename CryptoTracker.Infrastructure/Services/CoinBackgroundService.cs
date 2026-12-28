
using CryptoTracker.Application.DTOs;
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CryptoTracker.Infrastructure.Services;

public class CoinBackgroundService : BackgroundService
{
    private const int HistoryIntervalTicks = 6;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CoinBackgroundService> _logger;
    private int _ticks;

    public CoinBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<CoinBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Coin Background Service başlatıldı.");

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(10));


        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var marketDataService = scope.ServiceProvider
                    .GetRequiredService<ICoinMarketDataService>();

                var coinRepository = scope.ServiceProvider
                    .GetRequiredService<ICoinRepository>();

                var pricePublisher = scope.ServiceProvider
                    .GetRequiredService<IPriceUpdatePublisher>();

                var coins = await marketDataService.GetCoinsAsync(
                    stoppingToken);

                await coinRepository.UpsertCoinsAsync(
                    coins,
                    stoppingToken);

                _logger.LogInformation(
                    "{CoinCount} coin arka planda güncellendi.",
                    coins.Count);

                await PublishPriceUpdatesAsync(
                    pricePublisher,
                    coins,
                    stoppingToken);

                _ticks++;
                if (_ticks >= HistoryIntervalTicks)
                {
                    _ticks = 0;
                    await SavePriceHistoryAsync(
                        coinRepository,
                        coins,
                        stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Arka plan coin güncellemesi başarısız oldu.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task PublishPriceUpdatesAsync(
        IPriceUpdatePublisher pricePublisher,
        IReadOnlyList<Coin> coins,
        CancellationToken stoppingToken)
    {
        try
        {
            var updates = coins
                .Select(coin => new CoinPriceUpdateDto
                {
                    Symbol = coin.Symbol,
                    CurrentPrice = coin.CurrentPrice,
                    PriceChange24h = coin.PriceChange24h,
                    Volume24h = coin.Volume24h,
                    LastUpdated = coin.LastUpdated
                })
                .ToList();

            await pricePublisher.PublishAsync(updates, stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(
                ex,
                "Anlık fiyat bildirimi gönderilemedi.");
        }
    }

    private async Task SavePriceHistoryAsync(
        ICoinRepository coinRepository,
        IReadOnlyList<Coin> coins,
        CancellationToken stoppingToken)
    {
        try
        {
            var recordedAt = DateTime.UtcNow;

            var history = coins
                .Select(coin => new CoinPriceHistory
                {
                    Symbol = coin.Symbol,
                    Price = coin.CurrentPrice,
                    Volume24h = coin.Volume24h,
                    PriceChange24h = coin.PriceChange24h,
                    RecordedAt = recordedAt
                })
                .ToList();

            await coinRepository.AddPriceHistoryAsync(history, stoppingToken);

            _logger.LogInformation(
                "{HistoryCount} coin fiyat geçmişi kaydı eklendi.",
                history.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(
                ex,
                "Fiyat geçmişi kaydedilemedi.");
        }
    }
}
