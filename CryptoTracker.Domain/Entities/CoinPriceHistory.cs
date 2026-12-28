namespace CryptoTracker.Domain.Entities;

public class CoinPriceHistory
{
    public long Id { get; set; }

    public string Symbol { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public decimal Volume24h { get; set; }

    public decimal PriceChange24h { get; set; }

    public DateTime RecordedAt { get; set; }
}
