using System.ComponentModel.DataAnnotations;

namespace CryptoTracker.Application.DTOs.Auth;

public class RefreshTokenRequest
{
    [Required(ErrorMessage = "Refresh Token zorunludur.")]
    public string RefreshToken { get; set; } = string.Empty;
}
