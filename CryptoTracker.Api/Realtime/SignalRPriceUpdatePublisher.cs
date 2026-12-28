using CryptoTracker.Application.DTOs;
using CryptoTracker.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace CryptoTracker.Api.Realtime;

public sealed class SignalRPriceUpdatePublisher : IPriceUpdatePublisher
{
    private readonly IHubContext<PricesHub> _hubContext;

    public SignalRPriceUpdatePublisher(IHubContext<PricesHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task PublishAsync(
        IReadOnlyList<CoinPriceUpdateDto> updates,
        CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.SendAsync(
            "priceUpdated",
            updates,
            cancellationToken);
    }
}
