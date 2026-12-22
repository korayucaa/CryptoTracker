
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);

    Task<User?> GetByUsernameAsync(string username);

    Task AddAsync(User user);

    Task AddRefreshTokenAsync(RefreshToken refreshToken);

    Task<RefreshToken?> GetRefreshTokenAsync(string tokenHash);


    Task UpdateRefreshTokenAsync(RefreshToken refreshToken);

    Task<bool> RotateRefreshTokenAsync(
    RefreshToken currentToken,
    RefreshToken newRefreshToken,
    DateTime now);

    Task RevokeAllRefreshTokensAsync(int userId, DateTime now);
}
