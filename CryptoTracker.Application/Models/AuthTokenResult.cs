namespace CryptoTracker.Application.Models;

public class AuthTokenResult
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}