namespace ApexPost.Branch.Models;

/// <summary>One scanned parcel inside a dispatch bag (UC3).</summary>
public sealed class BagItem
{
    public required string TrackingNumber { get; init; }
    public required string RecipientName { get; init; }
    public required string City { get; init; }
    public DateTimeOffset ScannedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>A closed dispatch bag passed to the summary page as a complex
/// object through ShellNavigationQueryParameters (Part B / D6).</summary>
public sealed class DispatchBag
{
    public List<BagItem> Items { get; } = [];
    public DateTimeOffset StartedAtUtc { get; init; }
    public DateTimeOffset EndedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public int DuplicatesRejected { get; set; }
    public int Limit { get; init; }

    public bool IsFull => Items.Count >= Limit;
    public TimeSpan Duration => EndedAtUtc - StartedAtUtc;
}

/// <summary>Counter intake record (UC2). Stored on-device; uploaded to the API
/// as a shipment scan where the role allows.</summary>
public sealed class IntakeRecord
{
    public required string Id { get; init; }
    public required string TrackingNumber { get; init; }
    public required string Condition { get; set; }        // Good | Damaged | Wet | Opened
    public string? Notes { get; set; }
    public string? PhotoPath { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public bool HasPhoto => !string.IsNullOrEmpty(PhotoPath) && File.Exists(PhotoPath);

    /// <summary>"lat,lng" pair for the Coordinates converter; null when no fix.</summary>
    public string? CoordinatesRaw => Latitude is { } la && Longitude is { } lo
        ? FormattableString.Invariant($"{la},{lo}")
        : null;
}

/// <summary>A branch from Resources/Raw/branches.json (UC6).</summary>
public sealed class BranchLocation
{
    public required string Name { get; init; }
    public required string City { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public double? DistanceMeters { get; set; }
    public string? DistanceText { get; set; }
}

/// <summary>Group header for the grouped CSV preview CollectionView.</summary>
public sealed class CsvRowGroup : List<CsvRow>
{
    public required string Header { get; init; }
}

/// <summary>One parsed CSV row for the import preview (UC5).</summary>
public sealed class CsvRow
{
    public int LineNumber { get; init; }
    public string TrackingNumber { get; set; } = string.Empty;
    public double WeightKg { get; set; }
    public double Price { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;
    public string RecipientCity { get; set; } = string.Empty;
    public string Status { get; set; } = "Created";
    public bool IsValid { get; set; }
    public string? Error { get; set; }
    public string Result { get; set; } = string.Empty;   // "", "Created", "Duplicate", "Failed"
    public ShipmentDraft ToDraft() => new()
    {
        TrackingNumber = TrackingNumber.Trim(),
        WeightKg = WeightKg,
        Price = Price,
        RecipientName = RecipientName.Trim(),
        RecipientPhone = RecipientPhone.Trim(),
        RecipientAddress = RecipientAddress.Trim(),
        RecipientCity = RecipientCity.Trim(),
        Status = Status,
    };
}
