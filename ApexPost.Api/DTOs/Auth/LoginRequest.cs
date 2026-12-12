using System.ComponentModel.DataAnnotations;

namespace ApexPost.Api.DTOs.Auth;

/// <summary>Credentials submitted to the staff login endpoint.</summary>
public sealed class LoginRequest
{
    /// <summary>Staff account email address.</summary>
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Email must be a valid email address")]
    public string Email { get; init; } = string.Empty;

    /// <summary>Staff account password.</summary>
    [Required(ErrorMessage = "Password is required")]
    public string Password { get; init; } = string.Empty;
}
