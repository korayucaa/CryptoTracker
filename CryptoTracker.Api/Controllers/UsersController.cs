using CryptoTracker.Application.DTOs;
using CryptoTracker.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CryptoTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    [HttpGet("me")]
    [Authorize]
    public ActionResult<ApiResponse<UserProfileDto>> GetCurrentUser()
    {
        var profile = new UserProfileDto
        {
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            Email = User.FindFirstValue(ClaimTypes.Email),
            Username = User.FindFirstValue(ClaimTypes.Name),
            Role = User.FindFirstValue(ClaimTypes.Role)
        };

        return Ok(ApiResponse<UserProfileDto>.Ok(
            profile,
            "Kullanıcı bilgileri başarıyla getirildi."));
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public ActionResult<ApiResponse<object?>> AdminOnly()
    {
        return Ok(ApiResponse<object?>.Ok(
            null,
            "Admin erişimi başarılı."));
    }
}
