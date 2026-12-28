using CryptoTracker.Application.DTOs.Auth;
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace CryptoTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(
        RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request);

        return Ok(ApiResponse<AuthResponse>.Ok(
            result,
            "Kullanıcı başarıyla oluşturuldu."));
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(
        LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);

        return Ok(ApiResponse<AuthResponse>.Ok(
            result,
            "Giriş başarılı."));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh(
        RefreshTokenRequest request)
    {
        var result = await _authService.RefreshTokenAsync(
            request.RefreshToken);

        return Ok(ApiResponse<AuthResponse>.Ok(
            result,
            "Token başarıyla yenilendi."));
    }

    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponse<object?>>> Logout(
        RefreshTokenRequest request)
    {
        await _authService.LogoutAsync(request.RefreshToken);

        return Ok(ApiResponse<object?>.Ok(
            null,
            "Çıkış başarılı."));
    }
}
