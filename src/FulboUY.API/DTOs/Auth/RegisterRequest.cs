using System.ComponentModel.DataAnnotations;

namespace FulboUY.API.DTOs.Auth;

public class RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public required string Email { get; set; }

    [Required]
    [MinLength(8)]
    public required string Password { get; set; }

    /// <summary>Version of the privacy notice that the person accepted.</summary>
    public string? PrivacyVersion { get; set; }
}
