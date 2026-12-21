using CryptoTracker.Application.DTOs.Auth;
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        IUserRepository userRepository,
        IPasswordService passwordService,
        IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _passwordService = passwordService;
        _jwtTokenService = jwtTokenService;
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

        return CreateAuthResponse(user);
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

        return CreateAuthResponse(user);
    }

    private AuthResponse CreateAuthResponse(User user)
    {
        var tokenResult = _jwtTokenService.GenerateToken(user);

        return new AuthResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role,
            Token = tokenResult.Token,
            ExpiresAt = tokenResult.ExpiresAt
        };
    }
}