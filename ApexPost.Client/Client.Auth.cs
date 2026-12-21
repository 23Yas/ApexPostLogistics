using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;

namespace ApexPost.Client;

/// <summary>
/// Hand-written extension to the NSwag-generated client: staff sign-in and
/// bearer-token attachment. The generated contract has no auth endpoint, so
/// this partial class keeps every HTTP call inside ApexPost.Client.
/// </summary>
public partial class Client
{
    /// <summary>Bearer token attached to every request via <see cref="PrepareRequest"/>.</summary>
    public string? BearerToken { get; set; }

    partial void PrepareRequest(HttpClient client, HttpRequestMessage request, string url)
    {
        if (!string.IsNullOrEmpty(BearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", BearerToken);
        }
    }

    /// <summary>POST /api/auth/login - staff sign-in. Returns the JWT on success.</summary>
    /// <exception cref="ApiException{TResult}">API returned a non-success status.</exception>
    public virtual async Task<LoginResponse> LoginAsync(
        string email, string password, CancellationToken cancellationToken = default)
    {
        var url = BaseUrl.TrimEnd('/') + "/api/auth/login";
        using var content = new StringContent(
            JsonConvert.SerializeObject(new LoginRequest { Email = email, Password = password }),
            Encoding.UTF8, "application/json");

        using var response = await _httpClient.PostAsync(url, content, cancellationToken).ConfigureAwait(false);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            ProblemDetails? problem = null;
            try
            {
                problem = JsonConvert.DeserializeObject<ProblemDetails>(responseText);
            }
            catch (JsonException)
            {
                // Non-ProblemDetails body; surface raw text via the exception.
            }

            throw new ApiException<ProblemDetails>(
                problem?.Detail ?? problem?.Title ?? $"Sign-in failed ({(int)response.StatusCode})",
                (int)response.StatusCode, responseText, response.Headers
                    .ToDictionary(h => h.Key, h => h.Value),
                problem!, null);
        }

        var result = JsonConvert.DeserializeObject<LoginResponse>(responseText);
        return result ?? throw new ApiException("Empty login response", (int)response.StatusCode, responseText,
            new Dictionary<string, IEnumerable<string>>(), null);
    }
}

/// <summary>Staff login credentials (mirrors ApexPost.Api DTOs.Auth.LoginRequest).</summary>
public sealed class LoginRequest
{
    [JsonProperty("email")]
    public string Email { get; set; } = string.Empty;

    [JsonProperty("password")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>JWT issued after successful staff authentication.</summary>
public sealed class LoginResponse
{
    [JsonProperty("accessToken")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonProperty("tokenType")]
    public string TokenType { get; set; } = "Bearer";
}
