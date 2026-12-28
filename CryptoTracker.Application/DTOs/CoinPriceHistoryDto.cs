namespace CryptoTracker.Application.DTOs;

public class CoinPriceHistoryDto
{
    public string Symbol { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public decimal Volume24h { get; set; }

    public decimal PriceChange24h { get; set; }

    public DateTime RecordedAt { get; set; }
}
