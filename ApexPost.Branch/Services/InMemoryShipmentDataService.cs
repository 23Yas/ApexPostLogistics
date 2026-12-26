using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// Week 7 stand-in for the API. Returns the same shapes as
/// ApiShipmentDataService and simulates the API's error responses so every
/// screen can be built and demonstrated without the back end running.
/// </summary>
public sealed class InMemoryShipmentDataService : IShipmentDataService
{
    private static readonly string[] KnownStatuses =
        ["Created", "PickedUp", "InTransit", "OutForDelivery", "Delivered", "Failed"];

    private static readonly Dictionary<string, string[]> AllowedTransitions = new(StringComparer.Ordinal)
    {
        ["Created"] = ["PickedUp"],
        ["PickedUp"] = ["InTransit"],
        ["InTransit"] = ["OutForDelivery"],
        ["OutForDelivery"] = ["Delivered", "Failed"],
        ["Delivered"] = [],
        ["Failed"] = [],
    };

    private readonly List<ShipmentDetails> _shipments;
    private readonly List<ShipmentScanInfo> _scans = [];

    public InMemoryShipmentDataService()
    {
        var now = DateTimeOffset.UtcNow;
        _shipments =
        [
            New("APX-10000001", 1.20, 8.50, "Delivered", "Ava Reed", "0121 555 0101", "10 High Street", "Birmingham", now.AddDays(-6), [("Delivered", "Birmingham Hub", now.AddDays(-5))]),
            New("APX-10000002", 0.80, 6.00, "InTransit", "Ben Cole", "0161 555 0202", "22 Mill Lane", "Manchester", now.AddDays(-2), [("InTransit", "Manchester North", now.AddDays(-1))]),
            New("APX-10000003", 2.40, 12.75, "Created", "Chloe Moss", "0113 555 0303", "5 Queens Road", "Leeds", now.AddHours(-3), []),
            New("APX-10000004", 5.10, 22.00, "OutForDelivery", "Daniel Price", "020 555 0404", "1 City Road", "London", now.AddDays(-1), [("OutForDelivery", "London City", now.AddHours(-4))]),
            New("APX-10000005", 0.50, 4.25, "Failed", "Ella North", "029 555 0505", "9 Queen Street", "Cardiff", now.AddDays(-4), [("Failed", "Cardiff South", now.AddDays(-3))]),
            New("APX-10000006", 3.30, 15.40, "PickedUp", "Frank Osei", "0121 555 0606", "14 Temple Street", "Birmingham", now.AddHours(-8), [("PickedUp", "Birmingham Hub", now.AddHours(-7))]),
            New("APX-10000007", 1.00, 7.80, "InTransit", "Grace Hill", "0161 555 0707", "8 Deansgate", "Manchester", now.AddDays(-1), [("InTransit", "Manchester North", now.AddHours(-10))]),
            New("APX-10000008", 4.20, 19.90, "Created", "Harper Finch", "0113 555 0808", "3 Commercial Street", "Leeds", now.AddHours(-5), []),
            New("APX-10000009", 0.90, 5.50, "Delivered", "Imran Khan", "020 555 0909", "77 Kingsway", "London", now.AddDays(-7), [("Delivered", "London City", now.AddDays(-6))]),
            New("APX-10000010", 2.10, 11.30, "Created", "Jasmine Lee", "029 555 1010", "12 St Mary Street", "Cardiff", now.AddHours(-2), []),
            New("APX-10000011", 6.00, 28.00, "OutForDelivery", "Kai Turner", "0121 555 1111", "21 Bullring", "Birmingham", now.AddHours(-6), [("OutForDelivery", "Birmingham Hub", now.AddHours(-5))]),
            New("APX-10000012", 1.60, 9.10, "InTransit", "Lila Brooks", "0161 555 1212", "4 Oxford Road", "Manchester", now.AddDays(-1), [("InTransit", "Manchester North", now.AddHours(-20))]),
        ];

        foreach (var s in _shipments)
        {
            var ordinal = 0;
            foreach (var (type, location, at) in s.ScansSeed)
            {
                _scans.Add(new ShipmentScanInfo
                {
                    Id = Guid.NewGuid(),
                    TrackingNumber = s.TrackingNumber,
                    ScanType = type,
                    CourierId = "courier-001",
                    Location = location,
                    ScannedAtUtc = at,
                    Notes = type == "Delivered" ? "Signed by recipient" : string.Empty,
                });
                ordinal++;
            }
        }

        ShipmentDetails New(string tracking, double weight, double price, string status,
            string name, string phone, string address, string city, DateTimeOffset created,
            (string Type, string Location, DateTimeOffset At)[] scans)
        {
            var latest = scans.Length > 0 ? scans[^1] : ((string Type, string Location, DateTimeOffset At)?)null;
            return new ShipmentDetails
            {
                Id = Guid.NewGuid(),
                TrackingNumber = tracking,
                WeightKg = weight,
                Price = price,
                Status = status,
                RecipientName = name,
                RecipientPhone = phone,
                RecipientAddress = address,
                RecipientCity = city,
                LatestScanType = latest?.Type,
                LatestScanLocation = latest?.Location,
                LatestScanAtUtc = latest?.At,
                CreatedAtUtc = created,
                ScansSeed = scans,
            };
        }
    }

    public Task<PagedResult<ShipmentSummary>> GetShipmentsAsync(
        int page, int pageSize, string? status = null, string? city = null,
        CancellationToken cancellationToken = default)
    {
        var query = _shipments.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(s => string.Equals(s.Status, status, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(city))
        {
            query = query.Where(s => s.RecipientCity.Contains(city, StringComparison.OrdinalIgnoreCase));
        }

        var all = query.OrderByDescending(s => s.CreatedAtUtc).ToList();
        var items = all.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(ToSummary).ToList();
        return Task.FromResult(new PagedResult<ShipmentSummary>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            HasMore = page * pageSize < all.Count,
        });
    }

    public Task<ShipmentDetails> GetShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default)
        => Task.FromResult(Find(trackingNumber));

    public Task<IReadOnlyList<ShipmentScanInfo>> GetScansAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        Find(trackingNumber); // 404 when missing, like the API
        return Task.FromResult<IReadOnlyList<ShipmentScanInfo>>(
            _scans.Where(s => s.TrackingNumber == trackingNumber)
                .OrderByDescending(s => s.ScannedAtUtc).ToList());
    }

    public Task<ShipmentDetails> CreateShipmentAsync(ShipmentDraft draft, CancellationToken cancellationToken = default)
    {
        ValidateDraft(draft);
        if (_shipments.Any(s => s.TrackingNumber == draft.TrackingNumber))
        {
            throw new ApiServiceException(409, "Conflict",
                $"A shipment with tracking number {draft.TrackingNumber} already exists");
        }

        var created = new ShipmentDetails
        {
            Id = Guid.NewGuid(),
            TrackingNumber = draft.TrackingNumber,
            WeightKg = draft.WeightKg,
            Price = draft.Price,
            Status = "Created",
            RecipientName = draft.RecipientName,
            RecipientPhone = draft.RecipientPhone,
            RecipientAddress = draft.RecipientAddress,
            RecipientCity = draft.RecipientCity,
            CreatedAtUtc = DateTimeOffset.UtcNow,
        };
        _shipments.Add(created);
        return Task.FromResult(created);
    }

    public Task<ShipmentDetails> UpdateShipmentAsync(string trackingNumber, ShipmentDraft draft, CancellationToken cancellationToken = default)
    {
        var existing = Find(trackingNumber);
        ValidateDraft(draft);
        if (!string.Equals(draft.TrackingNumber, trackingNumber, StringComparison.Ordinal))
        {
            throw new ApiServiceException(400, "Bad Request", "Tracking number in URL must match request body");
        }

        var index = _shipments.IndexOf(existing);
        _shipments[index] = existing with
        {
            WeightKg = draft.WeightKg,
            Price = draft.Price,
            RecipientName = draft.RecipientName,
            RecipientPhone = draft.RecipientPhone,
            RecipientAddress = draft.RecipientAddress,
            RecipientCity = draft.RecipientCity,
        };
        return Task.FromResult(_shipments[index]);
    }

    public Task<ShipmentDetails> UpdateStatusAsync(string trackingNumber, string status, CancellationToken cancellationToken = default)
    {
        var existing = Find(trackingNumber);
        if (!KnownStatuses.Contains(status))
        {
            throw new ApiServiceException(400, "Bad Request", $"'{status}' is not a valid shipment status");
        }
        if (!AllowedTransitions.TryGetValue(existing.Status, out var allowed) || !allowed.Contains(status))
        {
            throw new ApiServiceException(409, "Conflict",
                $"Cannot transition shipment {trackingNumber} from {existing.Status} to {status}");
        }

        var index = _shipments.IndexOf(existing);
        _shipments[index] = existing with { Status = status };
        return Task.FromResult(_shipments[index]);
    }

    public Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        var existing = Find(trackingNumber);
        if (existing.Status != "Created")
        {
            throw new ApiServiceException(409, "Conflict",
                $"Shipment {trackingNumber} with status {existing.Status} cannot be deleted. Only shipments with status 'Created' can be deleted.");
        }

        _shipments.Remove(existing);
        _scans.RemoveAll(s => s.TrackingNumber == trackingNumber);
        return Task.CompletedTask;
    }

    public Task<bool> AddIntakeScanAsync(string trackingNumber, string location, string? notes, CancellationToken cancellationToken = default)
    {
        Find(trackingNumber); // throws 404 if unknown, like the API
        _scans.Add(new ShipmentScanInfo
        {
            Id = Guid.NewGuid(),
            TrackingNumber = trackingNumber,
            ScanType = "Pickup",
            Location = location,
            ScannedAtUtc = DateTimeOffset.UtcNow,
            Notes = notes,
        });
        return Task.FromResult(true);
    }

    // ---- helpers -------------------------------------------------------------------------------

    private ShipmentDetails Find(string trackingNumber)
        => _shipments.FirstOrDefault(s => s.TrackingNumber == trackingNumber)
           ?? throw new ApiServiceException(404, "Not Found", $"No shipment found with tracking number {trackingNumber}");

    private static ShipmentSummary ToSummary(ShipmentDetails s) => new()
    {
        Id = s.Id,
        TrackingNumber = s.TrackingNumber,
        WeightKg = s.WeightKg,
        Price = s.Price,
        Status = s.Status,
        RecipientName = s.RecipientName,
        RecipientCity = s.RecipientCity,
        LatestScanType = s.LatestScanType,
        LatestScanLocation = s.LatestScanLocation,
        LatestScanAtUtc = s.LatestScanAtUtc,
        CreatedAtUtc = s.CreatedAtUtc,
    };

    private static void ValidateDraft(ShipmentDraft draft)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(draft.TrackingNumber) || !System.Text.RegularExpressions.Regex.IsMatch(draft.TrackingNumber, @"^APX-\d{8}$"))
        {
            errors["trackingNumber"] = "Tracking number must match format APX-XXXXXXXX";
        }
        if (draft.WeightKg < 0.1 || draft.WeightKg > 70)
        {
            errors["weightKg"] = "Weight must be between 0.1 and 70 kg";
        }
        if (string.IsNullOrWhiteSpace(draft.RecipientName))
        {
            errors["recipientName"] = "Recipient name is required";
        }
        if (string.IsNullOrWhiteSpace(draft.RecipientPhone))
        {
            errors["recipientPhone"] = "Recipient phone is required";
        }
        if (string.IsNullOrWhiteSpace(draft.RecipientAddress))
        {
            errors["recipientAddress"] = "Recipient address is required";
        }
        if (string.IsNullOrWhiteSpace(draft.RecipientCity))
        {
            errors["recipientCity"] = "Recipient city is required";
        }
        if (draft.Price < 0 || draft.Price > 100000)
        {
            errors["price"] = "Price must be non-negative";
        }

        if (errors.Count > 0)
        {
            throw new ApiServiceException(400, "Validation failed", "One or more fields are invalid", errors);
        }
    }
}

/// <summary>Week 7 sign-in: accepts the seeded demo accounts without a server.</summary>
public sealed class InMemoryAuthService : IAuthService
{
    public Task<StaffSession> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new ApiServiceException(401, "Unauthorized", "Invalid email or password");
        }

        var role = email.Contains("admin", StringComparison.OrdinalIgnoreCase) || email.StartsWith("theo.", StringComparison.OrdinalIgnoreCase)
            ? "Admin"
            : email.StartsWith("chloe.", StringComparison.OrdinalIgnoreCase) || email.StartsWith("harper.", StringComparison.OrdinalIgnoreCase)
                ? "BranchManager"
                : email.Contains("auditor", StringComparison.OrdinalIgnoreCase) || email.StartsWith("daniel.", StringComparison.OrdinalIgnoreCase) || email.StartsWith("lila.", StringComparison.OrdinalIgnoreCase) || email.StartsWith("sofia.", StringComparison.OrdinalIgnoreCase)
                    ? "Auditor"
                    : "CounterClerk";

        return Task.FromResult(new StaffSession
        {
            AccessToken = "in-memory-token",
            Email = email.Trim(),
            DisplayName = email.Split('@')[0].Replace('.', ' '),
            Role = role,
        });
    }
}
