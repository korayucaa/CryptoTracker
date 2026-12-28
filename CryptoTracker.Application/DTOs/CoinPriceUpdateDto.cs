namespace CryptoTracker.Application.DTOs;

public class CoinPriceUpdateDto
{
    public string Symbol { get; set; } = string.Empty;

    public decimal CurrentPrice { get; set; }

    public decimal PriceChange24h { get; set; }

    public decimal Volume24h { get; set; }

    public DateTime LastUpdated { get; set; }
}
