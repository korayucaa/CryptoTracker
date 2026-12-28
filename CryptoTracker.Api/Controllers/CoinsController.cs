using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Models;
using CryptoTracker.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace CryptoTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CoinsController : ControllerBase
    {
        private readonly ICoinService _coinService;

        public CoinsController(ICoinService coinService)
        {
            _coinService = coinService;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<PagedResponse<CoinResponseDto>>>> GetCoins(
            [FromQuery] string? symbol,
            [FromQuery] string? sortBy,
            [FromQuery] bool descending = true,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(sortBy) &&
                !sortBy.Equals("priceChange", StringComparison.OrdinalIgnoreCase) &&
                !sortBy.Equals("volume", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(ApiResponse<PagedResponse<CoinResponseDto>>.Fail(
                    "Geçersiz sortBy değeri. Kullanılabilir değerler: priceChange, volume."));
            }

            var coins = await _coinService.GetCoinsAsync(
                symbol,
                sortBy,
                descending,
                page,
                pageSize,
                cancellationToken);

            return Ok(ApiResponse<PagedResponse<CoinResponseDto>>.Ok(
                coins,
                "Coin listesi başarıyla getirildi."));
        }

        [HttpGet("{symbol}")]
        public async Task<ActionResult<ApiResponse<CoinResponseDto>>> GetCoinBySymbol(
            string symbol,
            CancellationToken cancellationToken = default)
        {
            var coin = await _coinService.GetCoinBySymbolAsync(
                symbol,
                cancellationToken);

            if (coin is null)
            {
                return NotFound(ApiResponse<CoinResponseDto>.Fail(
                    "Coin bulunamadı."));
            }

            return Ok(ApiResponse<CoinResponseDto>.Ok(
                coin,
                "Coin bilgisi başarıyla getirildi."));
        }

        [HttpGet("{symbol}/history")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<CoinPriceHistoryDto>>>> GetCoinHistory(
            string symbol,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] int limit = 100,
            CancellationToken cancellationToken = default)
        {
            var coin = await _coinService.GetCoinBySymbolAsync(
                symbol,
                cancellationToken);

            if (coin is null)
            {
                return NotFound(
                    ApiResponse<IReadOnlyList<CoinPriceHistoryDto>>.Fail(
                        "Coin bulunamadı."));
            }

            var history = await _coinService.GetPriceHistoryAsync(
                symbol,
                from,
                to,
                limit,
                cancellationToken);

            return Ok(ApiResponse<IReadOnlyList<CoinPriceHistoryDto>>.Ok(
                history,
                "Fiyat geçmişi başarıyla getirildi."));
        }
    }
}
