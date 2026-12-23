using System.ComponentModel.DataAnnotations;

namespace LANMessenger.Shared.DTOs;

public sealed class RegisterRequest
{
    [Required]
    [RegularExpression("^[a-zA-Z0-9._-]{3,32}$")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string Password { get; set; } = string.Empty;
}
