using CryptoTracker.Application.DTOs;

namespace CryptoTracker.Application.Interfaces;

public interface IPriceUpdatePublisher
{
    Task PublishAsync(
        IReadOnlyList<CoinPriceUpdateDto> updates,
        CancellationToken cancellationToken = default);
}
