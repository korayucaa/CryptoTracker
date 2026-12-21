using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Models;
using CryptoTracker.Application.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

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
        [HttpGet("me")]
        [Authorize]
        public IActionResult GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var email = User.FindFirstValue(ClaimTypes.Email);
            var username = User.FindFirstValue(ClaimTypes.Name);
            var role = User.FindFirstValue(ClaimTypes.Role);

            return Ok(new
            {
                success = true,
                message = "Kullanıcı bilgileri başarıyla getirildi.",
                data = new
                {
                    userId,
                    username,
                    email,
                    role
                }
            });
        }
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public IActionResult AdminOnly()
        {
            return Ok(new
            {
                success = true,
                message = "Admin erişimi başarılı."
            });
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
                return BadRequest(new ApiResponse<PagedResponse<CoinResponseDto>>
                {
                    Success = false,
                    Message = "Geçersiz sortBy değeri. Kullanılabilir değerler: priceChange, volume.",
                    Data = null
                });
            }
            var coins = await _coinService.GetCoinsAsync(
                symbol,
                sortBy,
                descending,
                page,
                pageSize,
                cancellationToken);

            var response = new ApiResponse<PagedResponse<CoinResponseDto>>
            {
                Success = true,
                Message = "Coin listesi başarıyla getirildi.",
                Data = coins
            };

            return Ok(response);
        }
    }
}