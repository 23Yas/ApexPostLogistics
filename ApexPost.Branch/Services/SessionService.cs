using System.Text.Json;
using ApexPost.Client;
using ApexPostClient = ApexPost.Client.Client;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// Holds the signed-in staff session in memory for the app session.
/// Raises <see cref="SessionChanged"/> so the App can swap the window root
/// between the sign-in page and the Shell.
/// </summary>
public sealed class SessionService
{
    private readonly ApexPostClient? _client;

    public SessionService(ApexPostClient? client = null)
    {
        _client = client;
    }

    public StaffSession? Current { get; private set; }

    /// <summary>Message to show on the sign-in page after a session ends.</summary>
    public string? PendingNotice { get; private set; }

    public event EventHandler? SessionChanged;

    public void SetSession(StaffSession session)
    {
        Current = session;
        PendingNotice = null;
        if (_client is not null)
        {
            _client.BearerToken = session.AccessToken;
        }
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Normal sign-out: clears the token and returns to sign-in.</summary>
    public void SignOut()
    {
        Clear();
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Any 401 from the API means the session ended.</summary>
    public void NotifySessionExpired()
    {
        PendingNotice = "Session expired. Please sign in again.";
        Clear();
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Clear()
    {
        Current = null;
        if (_client is not null)
        {
            _client.BearerToken = null;
        }
    }
}

/// <summary>Decodes the role/name claims from a JWT without validating it.</summary>
public static class JwtClaims
{
    public static string? GetClaim(string token, params string[] names)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length < 2)
            {
                return null;
            }

            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var doc = JsonDocument.Parse(Convert.FromBase64String(payload));

            foreach (var name in names)
            {
                if (doc.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }
            }
        }
        catch (Exception)
        {
            // Malformed token: claims are optional for the app.
        }

        return null;
    }
}
