
namespace CryptoTracker.Domain.Entities
{
    public class Coin
    {
        public int Id { get; set; }

        public string Symbol { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public decimal CurrentPrice { get; set; }

        public decimal MarketCap { get; set; }

        public decimal Volume24h { get; set; }

        public decimal PriceChange24h { get; set; }

        public DateTime LastUpdated { get; set; }
    }
}
