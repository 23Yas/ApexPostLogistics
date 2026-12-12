using System.Net.Http.Headers;
using ApexPost.ApiClient;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace ApexPost.Admin.Client.Auth;

/// <summary>
/// Handles staff login/logout against the API's JWT endpoint and keeps the
/// HttpClient bearer header in sync with the auth state.
/// </summary>
public sealed class AdminAuthService : IDisposable
{
    private readonly HttpClient _http;
    private readonly ApexApiClient _api;
    private readonly AdminAuthStateProvider _authState;
    private readonly NavigationManager _navigation;
    private bool _sessionExpiredHandled;

    public AdminAuthService(
        HttpClient http,
        ApexApiClient api,
        AdminAuthStateProvider authState,
        NavigationManager navigation)
    {
        _http = http;
        _api = api;
        _authState = authState;
        _navigation = navigation;

        // Any 401 from the API means the token is expired/invalid: drop the
        // session and send the user back to Login.
        _api.Unauthorized += HandleUnauthorizedAsync;
    }

    /// <summary>Signs in with staff credentials. Returns an error message or null on success.</summary>
    public async Task<string?> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        LoginResponseDto response;
        try
        {
            response = await _api.LoginAsync(new LoginRequestDto
            {
                Email = email,
                Password = password
            }, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            return "Invalid email or password.";
        }
        catch (HttpRequestException ex)
        {
            return ApiErrorText.Format(ex);
        }

        if (string.IsNullOrWhiteSpace(response.AccessToken))
        {
            return "The API did not return an access token.";
        }

        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(response.TokenType, response.AccessToken);

        _authState.MarkUserAsAuthenticated(response.AccessToken);
        _sessionExpiredHandled = false;
        return null;
    }

    /// <summary>Clears the bearer header and auth state, then navigates to Login.</summary>
    public void Logout(bool navigateToLogin = true)
    {
        _http.DefaultRequestHeaders.Authorization = null;
        _authState.MarkUserAsLoggedOut();
        if (navigateToLogin)
        {
            _navigation.NavigateTo("/login", forceLoad: false);
        }
    }

    /// <summary>True when the current principal holds the Administrator role.</summary>
    public async Task<bool> IsAdministratorAsync()
    {
        var state = await _authState.GetAuthenticationStateAsync();
        return state.User.IsInRole("Admin");
    }

    private async Task HandleUnauthorizedAsync()
    {
        // Guard against loops: only react once per session.
        if (_sessionExpiredHandled) return;
        _sessionExpiredHandled = true;

        _http.DefaultRequestHeaders.Authorization = null;
        _authState.MarkUserAsLoggedOut();
        _navigation.NavigateTo("/login?expired=1", forceLoad: false);
        await Task.CompletedTask;
    }

    public void Dispose()
    {
        _api.Unauthorized -= HandleUnauthorizedAsync;
    }
}
