
using CryptoTracker.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CryptoTracker.Infrastructure.Services;

public class CoinBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CoinBackgroundService> _logger;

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

                var coins = await marketDataService.GetCoinsAsync(
                    stoppingToken);

                await coinRepository.UpsertCoinsAsync(
                    coins,
                    stoppingToken);

                _logger.LogInformation(
                    "{CoinCount} coin arka planda güncellendi.",
                    coins.Count);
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
}
