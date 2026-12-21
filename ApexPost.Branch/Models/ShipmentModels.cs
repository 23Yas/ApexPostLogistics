namespace ApexPost.Branch.Models;

/// <summary>One row in the shipments list (mirrors the v2 shipment response).</summary>
public sealed class ShipmentSummary
{
    public Guid Id { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
    public double WeightKg { get; init; }
    public double Price { get; init; }
    public string Status { get; init; } = string.Empty;
    public string RecipientName { get; init; } = string.Empty;
    public string RecipientCity { get; init; } = string.Empty;
    public string? LatestScanType { get; init; }
    public string? LatestScanLocation { get; init; }
    public DateTimeOffset? LatestScanAtUtc { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
}

/// <summary>Full shipment detail including recipient fields.</summary>
public sealed record ShipmentDetails
{
    public Guid Id { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
    public double WeightKg { get; init; }
    public double Price { get; init; }
    public string Status { get; init; } = string.Empty;
    public string RecipientName { get; init; } = string.Empty;
    public string RecipientPhone { get; init; } = string.Empty;
    public string RecipientAddress { get; init; } = string.Empty;
    public string RecipientCity { get; init; } = string.Empty;
    public string? LatestScanType { get; init; }
    public string? LatestScanLocation { get; init; }
    public DateTimeOffset? LatestScanAtUtc { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }

    /// <summary>In-memory seed scans used only by <c>InMemoryShipmentDataService</c>.</summary>
    public (string Type, string Location, DateTimeOffset At)[] ScansSeed { get; init; } = [];
}

/// <summary>A single scan-history entry.</summary>
public sealed class ShipmentScanInfo
{
    public Guid Id { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
    public string ScanType { get; init; } = string.Empty;
    public string CourierId { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public DateTimeOffset ScannedAtUtc { get; init; }
    public string Notes { get; init; } = string.Empty;
}

/// <summary>Editable shipment fields for create/edit forms.</summary>
public sealed class ShipmentDraft
{
    public string TrackingNumber { get; set; } = string.Empty;
    public double WeightKg { get; set; }
    public double Price { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;
    public string RecipientCity { get; set; } = string.Empty;
    public string Status { get; set; } = "Created";
}

/// <summary>One page of shipments. The API returns no total count, so HasMore is inferred.</summary>
public sealed class PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public bool HasMore { get; init; }
}

/// <summary>Signed-in staff member for the current session.</summary>
public sealed class StaffSession
{
    public required string AccessToken { get; init; }
    public required string Email { get; init; }
    public required string DisplayName { get; init; }
    public required string Role { get; init; }
}

/// <summary>
/// Error raised by data services. Carries the HTTP status and any per-field
/// validation messages from the API's ProblemDetails response.
/// </summary>
public sealed class ApiServiceException : Exception
{
    public int StatusCode { get; }
    public string? Detail { get; }
    public IReadOnlyDictionary<string, string> FieldErrors { get; }

    public ApiServiceException(int statusCode, string message, string? detail = null,
        IReadOnlyDictionary<string, string>? fieldErrors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Detail = detail;
        FieldErrors = fieldErrors ?? new Dictionary<string, string>();
    }

    public bool IsUnauthorized => StatusCode == 401;
    public bool IsForbidden => StatusCode == 403;
    public bool IsNotFound => StatusCode == 404;
    public bool IsConflict => StatusCode == 409;
    public bool IsValidation => StatusCode == 400;
    public bool IsRateLimited => StatusCode == 429;
}
