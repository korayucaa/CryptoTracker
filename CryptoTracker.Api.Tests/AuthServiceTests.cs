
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

    private AuthService CreateService()
    {
        return new AuthService(
            _userRepository,
            _passwordService,
            _jwtTokenService);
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

    private class FakeUserRepository : IUserRepository
    {
        public List<User> Users { get; } = [];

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
