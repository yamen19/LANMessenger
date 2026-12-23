using System.ComponentModel.DataAnnotations;

namespace LANMessenger.Shared.DTOs;

public sealed class LoginRequest
{
    [Required]
    [StringLength(32, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string Password { get; set; } = string.Empty;
}
