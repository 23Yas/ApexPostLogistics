using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using System.Text.Json;

namespace Week7.Blazor.Client.Auth;

public sealed class JwtAuthenticationStateProvider : AuthenticationStateProvider
{
    private string? accessToken;

    public string? AccessToken => accessToken;

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var principal = TryCreatePrincipal(accessToken)
            ?? new ClaimsPrincipal(new ClaimsIdentity());

        return Task.FromResult(new AuthenticationState(principal));
    }

    public void MarkUserAsAuthenticated(string token)
    {
        accessToken = token;
        var principal = TryCreatePrincipal(token)
            ?? new ClaimsPrincipal(new ClaimsIdentity());

        NotifyAuthenticationStateChanged(
            Task.FromResult(new AuthenticationState(principal)));
    }

    public void MarkUserAsLoggedOut()
    {
        accessToken = null;
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        NotifyAuthenticationStateChanged(
            Task.FromResult(new AuthenticationState(anonymous)));
    }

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
                    claims.Add(new Claim(prop.Name, prop.Value.GetString() ?? string.Empty));
                }
                else if (prop.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in prop.Value.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.String)
                        {
                            claims.Add(new Claim(prop.Name, item.GetString() ?? string.Empty));
                        }
                    }
                }
            }

            var identity = new ClaimsIdentity(
                claims, "jwt", nameType: "name", roleType: "role");

            return new ClaimsPrincipal(identity);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return null;
        }
    }
}
