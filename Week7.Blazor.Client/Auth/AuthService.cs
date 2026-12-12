using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Week7.Blazor.Client.Auth;

public sealed class AuthService(HttpClient httpClient, JwtAuthenticationStateProvider authState)
{
    public async Task<(bool Success, string Message)> LoginAsync(
        LoginRequest request, CancellationToken ct = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/login", request, ct);

        if (!response.IsSuccessStatusCode)
            return (false, "Login failed. Check your credentials.");

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(
            cancellationToken: ct);

        if (result is null || string.IsNullOrWhiteSpace(result.AccessToken))
            return (false, "The API did not return an access token.");

        authState.MarkUserAsAuthenticated(result.AccessToken);

        httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", result.AccessToken);

        return (true, "Login successful.");
    }

    public void Logout()
    {
        httpClient.DefaultRequestHeaders.Authorization = null;
        authState.MarkUserAsLoggedOut();
    }
}
