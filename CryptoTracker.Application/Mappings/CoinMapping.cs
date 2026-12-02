using CryptoTracker.Application.DTOs;
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Mappings
{
    public static class CoinMapping
    {
        public static CoinResponseDto ToDto(this Coin coin)
        {
            return new CoinResponseDto
            {
                Symbol = coin.Symbol,
                Name = coin.Name,
                CurrentPrice = coin.CurrentPrice,
                Volume24h = coin.Volume24h,
                PriceChange24h = coin.PriceChange24h,
                LastUpdated = coin.LastUpdated
            };
        }
    }
}