using System.Text.Json.Serialization;

namespace CryptoTracker.Infrastructure.Models
{
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public class BinanceTickerDto
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; } = string.Empty;

        [JsonPropertyName("lastPrice")]
        public decimal LastPrice { get; set; }

        [JsonPropertyName("priceChangePercent")]
        public decimal PriceChangePercent { get; set; }

        [JsonPropertyName("quoteVolume")]
        public decimal QuoteVolume { get; set; }
    }
}