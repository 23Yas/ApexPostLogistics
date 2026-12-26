using System.Net.Http;
using System.Text.Json;
using ApexPost.Branch.Models;
using ApexPost.Client;
using ApexPostClient = ApexPost.Client.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Week 8 data service: every call goes through the Week 4 typed client
/// (ApexPost.Client) with the session JWT attached. API errors are mapped to
/// <see cref="ApiServiceException"/>; a 401 clears the session via
/// <see cref="SessionService.NotifySessionExpired"/>.
/// </summary>
public sealed class ApiShipmentDataService : IShipmentDataService
{
    private readonly ApexPostClient _client;
    private readonly SessionService _session;

    public ApiShipmentDataService(ApexPostClient client, SessionService session)
    {
        _client = client;
        _session = session;
    }

    public async Task<PagedResult<ShipmentSummary>> GetShipmentsAsync(
        int page, int pageSize, string? status = null, string? city = null,
        CancellationToken cancellationToken = default)
    {
        var result = await GuardAsync(() =>
            _client.GetShipmentsV2Async(page, pageSize, NullIfEmpty(status), NullIfEmpty(city), cancellationToken));

        var items = result.Select(MapSummary).ToList();
        return new PagedResult<ShipmentSummary>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            HasMore = items.Count == pageSize,
        };
    }

    public async Task<ShipmentDetails> GetShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        var dto = await GuardAsync(() => _client.GetShipmentV2Async(trackingNumber, cancellationToken));
        return MapDetails(dto);
    }

    public async Task<IReadOnlyList<ShipmentScanInfo>> GetScansAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        var scans = await GuardAsync(() => _client.GetScansV2Async(trackingNumber, cancellationToken));
        return scans.Select(s => new ShipmentScanInfo
        {
            Id = s.Id,
            TrackingNumber = s.TrackingNumber,
            ScanType = s.ScanType,
            CourierId = s.CourierId,
            Location = s.Location,
            ScannedAtUtc = s.ScannedAtUtc,
            Notes = s.Notes,
        }).ToList();
    }

    public async Task<ShipmentDetails> CreateShipmentAsync(ShipmentDraft draft, CancellationToken cancellationToken = default)
    {
        var body = new CreateShipmentRequest
        {
            TrackingNumber = draft.TrackingNumber,
            WeightKg = draft.WeightKg,
            Price = draft.Price,
            RecipientName = draft.RecipientName,
            RecipientPhone = draft.RecipientPhone,
            RecipientAddress = draft.RecipientAddress,
            RecipientCity = draft.RecipientCity,
        };

        var dto = await GuardAsync(() => _client.CreateShipmentV2Async(body, cancellationToken));
        return MapDetails(dto);
    }

    public async Task<ShipmentDetails> UpdateShipmentAsync(string trackingNumber, ShipmentDraft draft, CancellationToken cancellationToken = default)
    {
        var body = new UpdateShipmentRequest
        {
            TrackingNumber = draft.TrackingNumber,
            WeightKg = draft.WeightKg,
            Price = draft.Price,
            RecipientName = draft.RecipientName,
            RecipientPhone = draft.RecipientPhone,
            RecipientAddress = draft.RecipientAddress,
            RecipientCity = draft.RecipientCity,
        };

        var dto = await GuardAsync(() => _client.UpdateShipmentV2Async(trackingNumber, body, cancellationToken));
        return MapDetails(dto);
    }

    public async Task<ShipmentDetails> UpdateStatusAsync(string trackingNumber, string status, CancellationToken cancellationToken = default)
    {
        var body = new UpdateStatusRequest { Status = status };
        await GuardAsync(() => _client.UpdateShipmentStatusV2Async(trackingNumber, body, cancellationToken));
        return await GetShipmentAsync(trackingNumber, cancellationToken);
    }

    public async Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        await GuardAsync(() => _client.DeleteShipmentV2Async(trackingNumber, cancellationToken));
    }

    /// <summary>
    /// UC2: records a counter intake as a shipment scan. Best effort - returns
    /// false (rather than throwing) when the API rejects it, e.g. 403 for roles
    /// that cannot upload scans; the on-device record is kept regardless.
    /// </summary>
    public async Task<bool> AddIntakeScanAsync(string trackingNumber, string location, string? notes, CancellationToken cancellationToken = default)
    {
        try
        {
            var courierId = JwtClaims.GetClaim(_client.BearerToken ?? string.Empty, "sub", "courierId") ?? "counter";
            var request = new ScanUploadRequest
            {
                Scans =
                [
                    new ShipmentScanDto
                    {
                        Id = Guid.NewGuid(),
                        TrackingNumber = trackingNumber,
                        ScanType = ScanType.Pickup,
                        CourierId = courierId,
                        Location = location,
                        ScannedAtUtc = DateTimeOffset.UtcNow,
                        Notes = notes,
                    },
                ],
            };
            await GuardAsync(() => _client.UploadScansV2Async(trackingNumber, request, cancellationToken));
            return true;
        }
        catch (ApiServiceException)
        {
            return false;
        }
    }

    // ---- helpers -------------------------------------------------------------------------------

    /// <summary>Runs a client call, translating ApiException/network failures.</summary>
    private async Task<T> GuardAsync<T>(Func<Task<T>> call)
    {
        try
        {
            return await call();
        }
        catch (ApiException ex)
        {
            throw MapApiException(ex);
        }
        catch (HttpRequestException)
        {
            throw Unreachable();
        }
        catch (TaskCanceledException)
        {
            throw Unreachable();
        }
    }

    private async Task GuardAsync(Func<Task> call)
    {
        try
        {
            await call();
        }
        catch (ApiException ex)
        {
            throw MapApiException(ex);
        }
        catch (HttpRequestException)
        {
            throw Unreachable();
        }
        catch (TaskCanceledException)
        {
            throw Unreachable();
        }
    }

    private ApiServiceException MapApiException(ApiException ex)
    {
        if (ex.StatusCode == 401)
        {
            _session.NotifySessionExpired();
            return new ApiServiceException(401, "Session expired");
        }

        var (detail, fieldErrors) = ParseProblemDetails(ex.Response);

        // Typed exceptions carry the deserialised ProblemDetails - prefer it.
        if (ex is ApiException<ProblemDetails> typed)
        {
            detail ??= typed.Result?.Detail ?? typed.Result?.Title;
        }

        return ex.StatusCode switch
        {
            400 => new ApiServiceException(400, "Validation failed", detail ?? "One or more fields are invalid", fieldErrors),
            403 => new ApiServiceException(403, "Forbidden", detail ?? "You don't have permission to perform this action."),
            404 => new ApiServiceException(404, "Not found", detail ?? "Shipment not found"),
            409 => new ApiServiceException(409, "Conflict", detail ?? "The request conflicts with the current state."),
            429 => new ApiServiceException(429, "Too many attempts", "Too many attempts. Please wait and try again."),
            _ => new ApiServiceException(ex.StatusCode, $"Server error ({ex.StatusCode})", detail),
        };
    }

    private static ApiServiceException Unreachable()
        => new(0, "Unreachable", "Can't reach the server. Check your connection and try again.");

    private static (string? Detail, Dictionary<string, string> FieldErrors) ParseProblemDetails(string? response)
    {
        var fieldErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? detail = null;

        if (string.IsNullOrWhiteSpace(response))
        {
            return (null, fieldErrors);
        }

        try
        {
            using var doc = JsonDocument.Parse(response);
            var root = doc.RootElement;

            if (root.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String)
            {
                detail = d.GetString();
            }
            else if (root.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String)
            {
                detail = t.GetString();
            }

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in errors.EnumerateObject())
                {
                    var messages = prop.Value.ValueKind == JsonValueKind.Array
                        ? prop.Value.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => s.Length > 0).ToList()
                        : [prop.Value.GetString() ?? string.Empty];
                    if (messages.Count > 0)
                    {
                        fieldErrors[prop.Name] = string.Join(" ", messages);
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Not JSON - ignore.
        }

        return (detail, fieldErrors);
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static ShipmentSummary MapSummary(ShipmentResponseV2 s) => new()
    {
        Id = s.Id,
        TrackingNumber = s.TrackingNumber,
        WeightKg = s.WeightKg,
        Price = s.Price,
        Status = s.Status,
        RecipientName = s.Recipient?.Name ?? string.Empty,
        RecipientCity = s.Recipient?.City ?? string.Empty,
        LatestScanType = s.LatestScan?.ScanType,
        LatestScanLocation = s.LatestScan?.Location,
        LatestScanAtUtc = s.LatestScan?.ScannedAtUtc,
        CreatedAtUtc = s.CreatedAtUtc,
    };

    private static ShipmentDetails MapDetails(ShipmentResponseV2 s) => new()
    {
        Id = s.Id,
        TrackingNumber = s.TrackingNumber,
        WeightKg = s.WeightKg,
        Price = s.Price,
        Status = s.Status,
        RecipientName = s.Recipient?.Name ?? string.Empty,
        RecipientPhone = s.Recipient?.Phone ?? string.Empty,
        RecipientAddress = s.Recipient?.Address ?? string.Empty,
        RecipientCity = s.Recipient?.City ?? string.Empty,
        LatestScanType = s.LatestScan?.ScanType,
        LatestScanLocation = s.LatestScan?.Location,
        LatestScanAtUtc = s.LatestScan?.ScannedAtUtc,
        CreatedAtUtc = s.CreatedAtUtc,
    };
}

/// <summary>Week 8 sign-in through POST /api/auth/login on the typed client.</summary>
public sealed class ApiAuthService : IAuthService
{
    private readonly ApexPostClient _client;

    public ApiAuthService(ApexPostClient client)
    {
        _client = client;
    }

    public async Task<StaffSession> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.LoginAsync(email.Trim(), password, cancellationToken);

            var role = JwtClaims.GetClaim(response.AccessToken, "role",
                "http://schemas.microsoft.com/ws/2008/06/identity/claims/role") ?? "CounterClerk";
            var name = JwtClaims.GetClaim(response.AccessToken, "name", "unique_name") ?? email;

            return new StaffSession
            {
                AccessToken = response.AccessToken,
                Email = email.Trim(),
                DisplayName = name,
                Role = role,
            };
        }
        catch (ApiException<ProblemDetails> ex)
        {
            var detail = ex.Result?.Detail ?? ex.Result?.Title;
            throw ex.StatusCode switch
            {
                401 => new ApiServiceException(401, "Unauthorized", detail ?? "Invalid email or password"),
                429 => new ApiServiceException(429, "Too many attempts", "Too many attempts. Please wait and try again."),
                _ => new ApiServiceException(ex.StatusCode, $"Sign-in failed ({ex.StatusCode})", detail),
            };
        }
        catch (HttpRequestException)
        {
            throw new ApiServiceException(0, "Unreachable", "Can't reach the server. Check your connection and try again.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiServiceException(0, "Unreachable", "Can't reach the server. Check your connection and try again.");
        }
    }
}
