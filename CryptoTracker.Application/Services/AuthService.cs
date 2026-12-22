
using CryptoTracker.Application.DTOs.Auth;
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;

    private static readonly TimeSpan RefreshTokenLifetime =
        TimeSpan.FromDays(7);

    public AuthService(
        IUserRepository userRepository,
        IPasswordService passwordService,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService)
    {
        _userRepository = userRepository;
        _passwordService = passwordService;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ArgumentException("Tüm alanlar zorunludur.");
        }

        if (request.Password.Length < 8)
        {
            throw new ArgumentException(
                "Parola en az 8 karakter olmalıdır.");
        }

        if (await _userRepository.GetByEmailAsync(email) is not null)
        {
            throw new InvalidOperationException(
                "Bu e-posta adresi zaten kayıtlı.");
        }

        if (await _userRepository.GetByUsernameAsync(username) is not null)
        {
            throw new InvalidOperationException(
                "Bu kullanıcı adı zaten kayıtlı.");
        }

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = _passwordService.HashPassword(request.Password),
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);

        return await CreateAuthResponseAsync(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _userRepository.GetByEmailAsync(email);

        if (user is null ||
            !_passwordService.VerifyPassword(
                request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException(
                "E-posta adresi veya parola hatalı.");
        }

        return await CreateAuthResponseAsync(user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new UnauthorizedAccessException("Refresh Token geçersiz.");

        var tokenHash = _refreshTokenService.HashToken(refreshToken);
        var storedToken = await _userRepository.GetRefreshTokenAsync(tokenHash);

        if (storedToken is null)
            throw new UnauthorizedAccessException(
                "Refresh Token geçersiz veya süresi dolmuş.");

        if (storedToken.RevokedAt != null &&
            storedToken.ReplacedByTokenHash != null)
        {
            await _userRepository.RevokeAllRefreshTokensAsync(
                storedToken.UserId,
                DateTime.UtcNow);

            throw new UnauthorizedAccessException(
                "Refresh Token tekrar kullanıldı. Güvenlik nedeniyle tüm oturumlar iptal edildi.");
        }

        if (!storedToken.IsActive)
            throw new UnauthorizedAccessException(
                "Refresh Token geçersiz veya süresi dolmuş.");

        var user = storedToken.User;
        var now = DateTime.UtcNow;

        var newRefreshToken = _refreshTokenService.GenerateToken();
        var newRefreshTokenHash = _refreshTokenService.HashToken(newRefreshToken);

        var newRefreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newRefreshTokenHash,
            CreatedAt = now,
            ExpiresAt = now.Add(RefreshTokenLifetime)
        };

        var rotated = await _userRepository.RotateRefreshTokenAsync(
            storedToken,
            newRefreshTokenEntity,
            now);

        if (!rotated)
            throw new UnauthorizedAccessException(
                "Refresh Token geçersiz veya daha önce kullanılmış.");

        var tokenResult = _jwtTokenService.GenerateToken(user);

        return new AuthResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role,
            Token = tokenResult.Token,
            ExpiresAt = tokenResult.ExpiresAt,
            RefreshToken = newRefreshToken,
            RefreshTokenExpiresAt = newRefreshTokenEntity.ExpiresAt
        };
    }
    public async Task LogoutAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new UnauthorizedAccessException("Refresh Token geçersiz.");

        var tokenHash = _refreshTokenService.HashToken(refreshToken);
        var storedToken = await _userRepository.GetRefreshTokenAsync(tokenHash);

        if (storedToken is null || !storedToken.IsActive)
            throw new UnauthorizedAccessException(
                "Refresh Token geçersiz veya süresi dolmuş.");

        storedToken.RevokedAt = DateTime.UtcNow;

        await _userRepository.UpdateRefreshTokenAsync(storedToken);
    }

    private async Task<AuthResponse> CreateAuthResponseAsync(User user)
    {
        var tokenResult = _jwtTokenService.GenerateToken(user);

        var refreshToken = _refreshTokenService.GenerateToken();
        var refreshTokenHash = _refreshTokenService.HashToken(refreshToken);

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.Add(RefreshTokenLifetime)
        };

        await _userRepository.AddRefreshTokenAsync(refreshTokenEntity);

        return new AuthResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role,
            Token = tokenResult.Token,
            ExpiresAt = tokenResult.ExpiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = refreshTokenEntity.ExpiresAt
        };
    }
}
