using CryptoTracker.Application.Models;
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Interfaces;

public interface IJwtTokenService
{
    AuthTokenResult GenerateToken(User user);
}