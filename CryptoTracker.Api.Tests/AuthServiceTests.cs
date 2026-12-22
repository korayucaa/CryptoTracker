
using CryptoTracker.Application.DTOs.Auth;
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Application.Models;
using CryptoTracker.Application.Services;
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Api.Tests;

public class AuthServiceTests
{
    private readonly FakeUserRepository _userRepository = new();
    private readonly FakePasswordService _passwordService = new();
    private readonly FakeJwtTokenService _jwtTokenService = new();
    private readonly FakeRefreshTokenService _refreshTokenService = new();

    private AuthService CreateService()
    {
        return new AuthService(
            _userRepository,
            _passwordService,
            _jwtTokenService,
            _refreshTokenService);
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesUserWithUserRole()
    {
        var service = CreateService();

        var request = new RegisterRequest
        {
            Username = "koray_test",
            Email = "koray@example.com",
            Password = "Test1234!"
        };

        var result = await service.RegisterAsync(request);

        Assert.Equal("koray_test", result.Username);
        Assert.Equal("koray@example.com", result.Email);
        Assert.Equal("User", result.Role);
        Assert.NotEmpty(result.Token);
        Assert.Single(_userRepository.Users);
    }

    [Fact]
    public async Task RegisterAsync_ExistingEmail_ThrowsException()
    {
        var service = CreateService();

        await service.RegisterAsync(new RegisterRequest
        {
            Username = "user1",
            Email = "koray@example.com",
            Password = "Test1234!"
        });

        var request = new RegisterRequest
        {
            Username = "user2",
            Email = "KORAY@example.com",
            Password = "Test1234!"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_ExistingUsername_ThrowsException()
    {
        var service = CreateService();

        await service.RegisterAsync(new RegisterRequest
        {
            Username = "koray_test",
            Email = "first@example.com",
            Password = "Test1234!"
        });

        var request = new RegisterRequest
        {
            Username = "koray_test",
            Email = "second@example.com",
            Password = "Test1234!"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_ShortPassword_ThrowsException()
    {
        var service = CreateService();

        var request = new RegisterRequest
        {
            Username = "koray_test",
            Email = "koray@example.com",
            Password = "1234567"
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.RegisterAsync(request));
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsToken()
    {
        var service = CreateService();

        await service.RegisterAsync(new RegisterRequest
        {
            Username = "koray_test",
            Email = "koray@example.com",
            Password = "Test1234!"
        });

        var result = await service.LoginAsync(new LoginRequest
        {
            Email = "KORAY@example.com",
            Password = "Test1234!"
        });

        Assert.Equal("koray_test", result.Username);
        Assert.NotEmpty(result.Token);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorizedException()
    {
        var service = CreateService();

        await service.RegisterAsync(new RegisterRequest
        {
            Username = "koray_test",
            Email = "koray@example.com",
            Password = "Test1234!"
        });

        var request = new LoginRequest
        {
            Email = "koray@example.com",
            Password = "Wrong123!"
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.LoginAsync(request));
    }

    [Fact]
    public async Task LoginAsync_NonExistingUser_ThrowsUnauthorizedException()
    {
        var service = CreateService();

        var request = new LoginRequest
        {
            Email = "unknown@example.com",
            Password = "Test1234!"
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.LoginAsync(request));
    }

    [Fact]
    public async Task RefreshTokenAsync_ValidToken_ReturnsNewTokenPair()
    {
        var service = CreateService();

        var registerResult = await service.RegisterAsync(
            new RegisterRequest
            {
                Username = "koray_test",
                Email = "koray@example.com",
                Password = "Test1234!"
            });

        var oldRefreshToken = registerResult.RefreshToken;

        var result = await service.RefreshTokenAsync(oldRefreshToken);

        Assert.NotEmpty(result.Token);
        Assert.NotEmpty(result.RefreshToken);
        Assert.NotEqual(oldRefreshToken, result.RefreshToken);

        Assert.Equal(2, _userRepository.RefreshTokens.Count);
        Assert.NotNull(_userRepository.RefreshTokens[0].RevokedAt);
    }

    [Fact]
    public async Task RefreshTokenAsync_InvalidToken_ThrowsUnauthorizedException()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.RefreshTokenAsync("invalid-token"));
    }
    [Fact]
    public async Task RefreshTokenAsync_ReusedToken_RevokesAllUserTokens()
    {
        var service = CreateService();

        var registerResult = await service.RegisterAsync(
            new RegisterRequest
            {
                Username = "koray_reuse_test",
                Email = "koray.reuse@example.com",
                Password = "Test1234!"
            });

        var oldRefreshToken = registerResult.RefreshToken;

        // İlk kullanım: Token başarıyla yenilenir.
        var refreshResult = await service.RefreshTokenAsync(oldRefreshToken);

        Assert.NotEmpty(refreshResult.RefreshToken);

        // Eski token tekrar kullanılırsa tüm oturumlar iptal edilmeli.
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.RefreshTokenAsync(oldRefreshToken));

        // Kullanıcıya ait bütün Refresh Token'lar iptal edilmiş olmalı.
        Assert.All(
            _userRepository.RefreshTokens,
            token => Assert.NotNull(token.RevokedAt));
    }
    [Fact]
    public async Task LogoutAsync_ValidRefreshToken_RevokesToken()
    {
        var service = CreateService();

        var registerResult = await service.RegisterAsync(
            new RegisterRequest
            {
                Username = "koray_logout_test",
                Email = "koray.logout@example.com",
                Password = "Test1234!"
            });

        var refreshToken = registerResult.RefreshToken;

        await service.LogoutAsync(refreshToken);

        var storedToken = _userRepository.RefreshTokens
            .Single();

        Assert.NotNull(storedToken.RevokedAt);
        Assert.False(storedToken.IsActive);
    }
    private class FakeUserRepository : IUserRepository
    {
        public List<User> Users { get; } = [];

        public List<RefreshToken> RefreshTokens { get; } = [];

        public Task<User?> GetByEmailAsync(string email)
        {
            return Task.FromResult(
                Users.FirstOrDefault(u => u.Email == email));
        }

        public Task<User?> GetByUsernameAsync(string username)
        {
            return Task.FromResult(
                Users.FirstOrDefault(u => u.Username == username));
        }

        public Task AddAsync(User user)
        {
            user.Id = Users.Count + 1;
            Users.Add(user);

            return Task.CompletedTask;
        }

        public Task AddRefreshTokenAsync(RefreshToken refreshToken)
        {
            refreshToken.Id = RefreshTokens.Count + 1;
            RefreshTokens.Add(refreshToken);

            return Task.CompletedTask;
        }

        public Task<RefreshToken?> GetRefreshTokenAsync(string tokenHash)
        {
            var refreshToken = RefreshTokens.FirstOrDefault(
                rt => rt.TokenHash == tokenHash);

            if (refreshToken is not null)
            {
                refreshToken.User = Users.First(
                    u => u.Id == refreshToken.UserId);
            }

            return Task.FromResult(refreshToken);
        }

        public Task UpdateRefreshTokenAsync(RefreshToken refreshToken)
        {
            return Task.CompletedTask;
        }
        public Task<bool> RotateRefreshTokenAsync(
                RefreshToken currentToken,
                RefreshToken newRefreshToken,
                DateTime now)
        {
            var storedToken = RefreshTokens.FirstOrDefault(rt =>
                ReferenceEquals(rt, currentToken) &&
                rt.RevokedAt == null &&
                rt.ExpiresAt > now);

            if (storedToken is null)
                return Task.FromResult(false);

            storedToken.RevokedAt = now;
            storedToken.ReplacedByTokenHash = newRefreshToken.TokenHash;

            RefreshTokens.Add(newRefreshToken);

            return Task.FromResult(true);
        }
        public Task RevokeAllRefreshTokensAsync(int userId, DateTime now)
        {
            foreach (var token in RefreshTokens.Where(rt =>
                rt.UserId == userId && rt.RevokedAt == null))
            {
                token.RevokedAt = now;
            }

            return Task.CompletedTask;
        }
    }

    private class FakePasswordService : IPasswordService
    {
        public string HashPassword(string password)
        {
            return $"HASH_{password}";
        }

        public bool VerifyPassword(string password, string passwordHash)
        {
            return passwordHash == $"HASH_{password}";
        }
    }
    private class FakeRefreshTokenService : IRefreshTokenService
    {
        public string GenerateToken()
        {
            return Guid.NewGuid().ToString();
        }

        public string HashToken(string token)
        {
            return $"HASH_{token}";
        }
    }
    private class FakeJwtTokenService : IJwtTokenService
    {
        public AuthTokenResult GenerateToken(User user)
        {
            return new AuthTokenResult
            {
                Token = "test-jwt-token",
                ExpiresAt = DateTime.UtcNow.AddMinutes(60)
            };
        }
    }
}
