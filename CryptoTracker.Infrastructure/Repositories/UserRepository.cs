
using CryptoTracker.Application.Interfaces;
using CryptoTracker.Domain.Entities;
using CryptoTracker.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CryptoTracker.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username);
    }

    public async Task AddAsync(User user)
    {
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task AddRefreshTokenAsync(RefreshToken refreshToken)
    {
        await _context.RefreshTokens.AddAsync(refreshToken);
        await _context.SaveChangesAsync();
    }

    public async Task<RefreshToken?> GetRefreshTokenAsync(string tokenHash)
    {
        return await _context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);
    }

    public async Task UpdateRefreshTokenAsync(RefreshToken refreshToken)
    {
        _context.RefreshTokens.Update(refreshToken);
        await _context.SaveChangesAsync();
    }
    public async Task<bool> RotateRefreshTokenAsync(
    RefreshToken currentToken,
    RefreshToken newRefreshToken,
    DateTime now)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var affectedRows = await _context.RefreshTokens
                .Where(rt =>
                    rt.Id == currentToken.Id &&
                    rt.RevokedAt == null &&
                    rt.ExpiresAt > now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(rt => rt.RevokedAt, now)
                    .SetProperty(
                        rt => rt.ReplacedByTokenHash,
                        newRefreshToken.TokenHash));

            if (affectedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            await _context.RefreshTokens.AddAsync(newRefreshToken);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
    public async Task RevokeAllRefreshTokensAsync(int userId, DateTime now)
    {
        await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.RevokedAt, now));
    }
}
