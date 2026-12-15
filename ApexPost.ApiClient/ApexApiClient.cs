using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ApexPost.ApiClient;

/// <summary>Source-generated JSON context matching the v2 API contract (camelCase, enums as strings).</summary>
public static class ApiJson
{
    // Must use the generated Default singleton: `new ApiJsonContext()` bypasses the
    // JsonSourceGenerationOptions (naming policy) and falls back to PascalCase.
    public static ApiJsonContext Context => ApiJsonContext.Default;
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, Converters = [typeof(JsonStringEnumConverter)])]
[JsonSerializable(typeof(ShipmentResponseV2))]
[JsonSerializable(typeof(CreateShipmentRequest))]
[JsonSerializable(typeof(UpdateShipmentRequest))]
[JsonSerializable(typeof(ScanUploadRequest))]
[JsonSerializable(typeof(ScanUploadResponse))]
[JsonSerializable(typeof(ScanRejectionDto))]
[JsonSerializable(typeof(ShipmentScanDto))]
[JsonSerializable(typeof(ShipmentScanResponseDto))]
[JsonSerializable(typeof(ProblemDetailsDto))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
[JsonSerializable(typeof(LoginRequestDto))]
[JsonSerializable(typeof(LoginResponseDto))]
[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(SaveProductRequestDto))]
[JsonSerializable(typeof(List<ShipmentResponseV2>))]
[JsonSerializable(typeof(List<ProductDto>))]
[JsonSerializable(typeof(List<ShipmentScanResponseDto>))]
public partial class ApiJsonContext : JsonSerializerContext { }

public sealed class ShipmentResponseV2
{
    public Guid Id { get; set; }
    public string TrackingNumber { get; set; } = "";
    public decimal WeightKg { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = "";
    public RecipientDto? Recipient { get; set; }
    public LatestScanDto? LatestScan { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class RecipientDto
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
}

public sealed class LatestScanDto
{
    public string ScanType { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTimeOffset ScannedAtUtc { get; set; }
}

public sealed class CreateShipmentRequest
{
    public string TrackingNumber { get; set; } = "";
    public decimal WeightKg { get; set; }
    public string RecipientName { get; set; } = "";
    public string RecipientPhone { get; set; } = "";
    public string RecipientAddress { get; set; } = "";
    public string RecipientCity { get; set; } = "";
    public decimal Price { get; set; }
}

public sealed class ScanUploadRequest
{
    public List<ShipmentScanDto> Scans { get; set; } = new();
}

public sealed class ShipmentScanDto
{
    public Guid Id { get; set; }
    public string TrackingNumber { get; set; } = "";
    public ScanType ScanType { get; set; }
    public string CourierId { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTimeOffset ScannedAtUtc { get; set; }
    public string Notes { get; set; } = "";
}

public enum ScanType { Pickup, InTransit, Delivered, Failed }

public sealed class ScanUploadResponse
{
    public int Accepted { get; set; }
    public int DuplicatesSkipped { get; set; }
    public int Rejected { get; set; }
    public List<ScanRejectionDto>? Rejections { get; set; }
}

public sealed class ScanRejectionDto
{
    public Guid ScanId { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class ProblemDetailsDto
{
    public string? Title { get; set; }
    public int? Status { get; set; }
    public string? Detail { get; set; }

    /// <summary>Field-level validation errors from ValidationProblemDetails (RFC 7807 `errors`).</summary>
    public Dictionary<string, string[]>? Errors { get; set; }
}

/// <summary>Staff credentials submitted to POST api/auth/login.</summary>
public sealed class LoginRequestDto
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

/// <summary>JWT bearer token returned by the staff login endpoint.</summary>
public sealed class LoginResponseDto
{
    public string AccessToken { get; set; } = "";
    public string TokenType { get; set; } = "Bearer";
}

/// <summary>Editable fields of an existing shipment (PUT api/v2/shipments/{trackingNumber}).</summary>
public sealed class UpdateShipmentRequest
{
    public string TrackingNumber { get; set; } = "";
    public decimal WeightKg { get; set; }
    public decimal Price { get; set; }
    public string RecipientName { get; set; } = "";
    public string RecipientPhone { get; set; } = "";
    public string RecipientAddress { get; set; } = "";
    public string RecipientCity { get; set; } = "";
}

/// <summary>A recorded scan event as returned by GET api/v2/shipments/{trackingNumber}/scans.</summary>
public sealed class ShipmentScanResponseDto
{
    public Guid Id { get; set; }
    public string TrackingNumber { get; set; } = "";
    public string ScanType { get; set; } = "";
    public string CourierId { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTimeOffset ScannedAtUtc { get; set; }
    public string Notes { get; set; } = "";
}

/// <summary>Product catalog entry returned by the products API.</summary>
public sealed class ProductDto
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public string TaxCategory { get; set; } = "";
}

/// <summary>Fields required to create or update a product (POST/PUT api/products).</summary>
public sealed class SaveProductRequestDto
{
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public string TaxCategory { get; set; } = "";
}

/// <summary>
/// Maps an API failure to a short user-facing message. Understands the RFC 7807
/// ProblemDetails bodies the API returns for 400/401/403/404/409.
/// </summary>
public static class ApiErrorText
{
    /// <summary>Builds a friendly message for an <see cref="HttpRequestException"/> thrown by <see cref="ApexApiClient"/>.</summary>
    public static string Format(HttpRequestException ex)
    {
        var detail = TryExtractDetail(ex.Message);
        return ex.StatusCode switch
        {
            System.Net.HttpStatusCode.BadRequest => $"Bad request: {detail ?? "the API rejected the submitted data."}",
            System.Net.HttpStatusCode.Unauthorized => "Your session has expired or is invalid. Please sign in again.",
            System.Net.HttpStatusCode.Forbidden => $"Access denied: {detail ?? "your account does not have permission for this action."}",
            System.Net.HttpStatusCode.NotFound => $"Not found: {detail ?? "the requested item does not exist."}",
            System.Net.HttpStatusCode.Conflict => $"Conflict: {detail ?? "the request conflicts with existing data."}",
            null => $"Unable to reach the API: {ex.Message}",
            _ => $"API error {ex.StatusCode.GetValueOrDefault()}: {detail ?? ex.StatusCode.GetValueOrDefault().ToString()}"
        };
    }

    /// <summary>Returns true when the exception represents an expired/invalid token.</summary>
    public static bool IsUnauthorized(HttpRequestException ex)
        => ex.StatusCode == System.Net.HttpStatusCode.Unauthorized;

    private static string? TryExtractDetail(string message)
    {
        // ApexApiClient embeds the ProblemDetails detail as "API error {status}: {detail}".
        var colon = message.IndexOf(": ", StringComparison.Ordinal);
        if (colon < 0) return null;
        var tail = message[(colon + 2)..];
        return string.IsNullOrWhiteSpace(tail) ? null : tail;
    }
}

/// <summary>Typed API client for the v2 ApexPost API.</summary>
public sealed class ApexApiClient
{
    /// <summary>Raised when the API returns 401 so the app can return to Login.</summary>
    public event Func<Task>? Unauthorized;

    private readonly HttpClient _http;

    public ApexApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<ShipmentResponseV2?> GetShipmentAsync(string trackingNumber, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"api/v2/shipments/{trackingNumber}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<ShipmentResponseV2>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ShipmentResponseV2);
    }

    public async Task<ShipmentResponseV2> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("api/v2/shipments", request, ApiJson.Context.CreateShipmentRequest, ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<ShipmentResponseV2>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ShipmentResponseV2)!;
    }

    public async Task<ScanUploadResponse> UploadScansAsync(string trackingNumber, List<ShipmentScanDto> scans, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync($"api/v2/shipments/{trackingNumber}/scans",
            new ScanUploadRequest { Scans = scans }, ApiJson.Context.ScanUploadRequest, ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<ScanUploadResponse>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ScanUploadResponse)!;
    }

    /// <summary>Authenticates staff credentials against POST api/auth/login and returns the JWT.</summary>
    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", request, ApiJson.Context.LoginRequestDto, ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<LoginResponseDto>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.LoginResponseDto)!;
    }

    /// <summary>Paged shipment search via GET api/v2/shipments (supports status and city filters).</summary>
    public async Task<List<ShipmentResponseV2>> SearchShipmentsAsync(
        int page = 1, int pageSize = 20, string? status = null, string? city = null, CancellationToken ct = default)
    {
        var query = $"api/v2/shipments?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(status)) query += $"&status={Uri.EscapeDataString(status)}";
        if (!string.IsNullOrWhiteSpace(city)) query += $"&city={Uri.EscapeDataString(city)}";

        var response = await _http.GetAsync(query, ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<List<ShipmentResponseV2>>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ListShipmentResponseV2)
            ?? new List<ShipmentResponseV2>();
    }

    /// <summary>Replaces editable shipment details via PUT api/v2/shipments/{trackingNumber} (Admin role).</summary>
    public async Task<ShipmentResponseV2> UpdateShipmentAsync(string trackingNumber, UpdateShipmentRequest request, CancellationToken ct = default)
    {
        var response = await _http.PutAsJsonAsync($"api/v2/shipments/{trackingNumber}", request, ApiJson.Context.UpdateShipmentRequest, ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<ShipmentResponseV2>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ShipmentResponseV2)!;
    }

    /// <summary>Deletes a shipment via DELETE api/v2/shipments/{trackingNumber} (Admin role; only while status is Created).</summary>
    public async Task DeleteShipmentAsync(string trackingNumber, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"api/v2/shipments/{trackingNumber}", ct);
        await EnsureSuccessWithProblemDetails(response, ct);
    }

    /// <summary>Returns the recorded scan history for a shipment (empty list when none).</summary>
    public async Task<List<ShipmentScanResponseDto>> GetScansAsync(string trackingNumber, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"api/v2/shipments/{trackingNumber}/scans", ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<List<ShipmentScanResponseDto>>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ListShipmentScanResponseDto)
            ?? new List<ShipmentScanResponseDto>();
    }

    /// <summary>Gets all products in the catalog (authenticated).</summary>
    public async Task<List<ProductDto>> GetProductsAsync(CancellationToken ct = default)
    {
        var response = await _http.GetAsync("api/products", ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<List<ProductDto>>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ListProductDto)
            ?? new List<ProductDto>();
    }

    /// <summary>Gets one product by identifier; returns null on 404.</summary>
    public async Task<ProductDto?> GetProductAsync(Guid id, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"api/products/{id}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<ProductDto>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ProductDto);
    }

    /// <summary>Creates a product via POST api/products; 409 means the SKU already exists.</summary>
    public async Task<ProductDto> CreateProductAsync(SaveProductRequestDto request, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("api/products", request, ApiJson.Context.SaveProductRequestDto, ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<ProductDto>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ProductDto)!;
    }

    /// <summary>Replaces editable product fields via PUT api/products/{id}; SKU is immutable.</summary>
    public async Task<ProductDto> UpdateProductAsync(Guid id, SaveProductRequestDto request, CancellationToken ct = default)
    {
        var response = await _http.PutAsJsonAsync($"api/products/{id}", request, ApiJson.Context.SaveProductRequestDto, ct);
        await EnsureSuccessWithProblemDetails(response, ct);
        return JsonSerializer.Deserialize<ProductDto>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ProductDto)!;
    }

    /// <summary>Deletes a product via DELETE api/products/{id}; returns false when it does not exist.</summary>
    public async Task<bool> DeleteProductAsync(Guid id, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"api/products/{id}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return false;
        await EnsureSuccessWithProblemDetails(response, ct);
        return true;
    }

    /// <summary>Reads ProblemDetails on error responses and throws a friendly exception.</summary>
    private async Task EnsureSuccessWithProblemDetails(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            // Expired/invalid token: notify the app to return to Login.
            // (The MAUI app clears SecureStorage in its own handler before this runs.)
            if (Unauthorized is not null)
            {
                await Unauthorized.Invoke();
            }
        }
        string? detail = null;
        var fieldErrors = "";
        try
        {
            var problem = JsonSerializer.Deserialize<ProblemDetailsDto>(await response.Content.ReadAsStringAsync(ct), ApiJson.Context.ProblemDetailsDto);
            detail = problem?.Detail ?? problem?.Title;
            if (problem?.Errors is { Count: > 0 })
            {
                fieldErrors = " [" + string.Join("; ", problem.Errors.Select(kv => $"{kv.Key}: {string.Join(", ", kv.Value)}")) + "]";
            }
        }
        catch { /* malformed body - fall through */ }
        throw new HttpRequestException($"API error {(int)response.StatusCode}: {detail ?? response.ReasonPhrase}{fieldErrors}", null, response.StatusCode);
    }
}
