using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace ApexPost.Admin.Client.Auth;

/// <summary>
/// In-memory JWT authentication state for the admin panel. The token is parsed
/// (not validated - the API validates it) to build claims for route guards and
/// to detect expiry before calls are made.
/// </summary>
public sealed class AdminAuthStateProvider : AuthenticationStateProvider
{
    private const string RoleClaimType = "role";
    private string? accessToken;

    /// <summary>The raw bearer token, or null when logged out.</summary>
    public string? AccessToken => accessToken;

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var principal = TryCreatePrincipal(accessToken)
            ?? new ClaimsPrincipal(new ClaimsIdentity());

        return Task.FromResult(new AuthenticationState(principal));
    }

    /// <summary>Stores the token and notifies listeners of the new principal.</summary>
    public void MarkUserAsAuthenticated(string token)
    {
        accessToken = token;
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    /// <summary>Clears the token and notifies listeners the user is anonymous.</summary>
    public void MarkUserAsLoggedOut()
    {
        if (accessToken is null) return;
        accessToken = null;
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    /// <summary>True when the stored token's exp claim has passed.</summary>
    public bool IsTokenExpired()
        => accessToken is not null && TryCreatePrincipal(accessToken) is null;

    private static ClaimsPrincipal? TryCreatePrincipal(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        try
        {
            var parts = token.Split('.');
            if (parts.Length != 3) return null;

            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(
                payload.Length + (4 - payload.Length % 4) % 4, '=');

            using var doc = JsonDocument.Parse(
                Convert.FromBase64String(payload));

            var root = doc.RootElement;

            if (root.TryGetProperty("exp", out var exp) &&
                exp.TryGetInt64(out var seconds) &&
                DateTimeOffset.FromUnixTimeSeconds(seconds) <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            var claims = new List<Claim>();
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name is "exp" or "nbf" or "iat") continue;

                if (prop.Value.ValueKind == JsonValueKind.String)
                {
                    claims.Add(NormalizeClaim(prop.Name, prop.Value.GetString() ?? string.Empty));
                }
                else if (prop.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in prop.Value.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.String)
                        {
                            claims.Add(NormalizeClaim(prop.Name, item.GetString() ?? string.Empty));
                        }
                    }
                }
            }

            var identity = new ClaimsIdentity(
                claims, "jwt", nameType: "name", roleType: RoleClaimType);

            return new ClaimsPrincipal(identity);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// JwtSecurityTokenHandler may emit the role claim under either "role" or the
    /// long ClaimTypes.Role URI depending on configuration; normalize both to "role".
    /// </summary>
    private static Claim NormalizeClaim(string name, string value)
        => name is "role" or ClaimTypes.Role
            ? new Claim(RoleClaimType, value)
            : new Claim(name, value);
}
