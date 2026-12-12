namespace ApexPost.Api.DTOs.Auth;

/// <summary>JWT issued after successful staff authentication.</summary>
public sealed class LoginResponse
{
    /// <summary>Bearer token to send in the Authorization header.</summary>
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>Authentication scheme for the access token.</summary>
    public string TokenType { get; init; } = "Bearer";
}
