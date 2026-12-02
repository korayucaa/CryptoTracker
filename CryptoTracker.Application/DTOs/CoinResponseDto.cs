namespace CryptoTracker.Application.DTOs
{
    public class CoinResponseDto
    {
        public string Symbol { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public decimal CurrentPrice { get; set; }

        public decimal Volume24h { get; set; }

        public decimal PriceChange24h { get; set; }

        public DateTime LastUpdated { get; set; }
    }
}