using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// The only data contract the app uses. Implemented by
/// <see cref="InMemoryShipmentDataService"/> (Week 7) and
/// <see cref="ApiShipmentDataService"/> (Week 8) with identical shapes.
/// </summary>
public interface IShipmentDataService
{
    Task<PagedResult<ShipmentSummary>> GetShipmentsAsync(
        int page, int pageSize, string? status = null, string? city = null,
        CancellationToken cancellationToken = default);

    Task<ShipmentDetails> GetShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ShipmentScanInfo>> GetScansAsync(string trackingNumber, CancellationToken cancellationToken = default);

    Task<ShipmentDetails> CreateShipmentAsync(ShipmentDraft draft, CancellationToken cancellationToken = default);

    Task<ShipmentDetails> UpdateShipmentAsync(string trackingNumber, ShipmentDraft draft, CancellationToken cancellationToken = default);

    Task<ShipmentDetails> UpdateStatusAsync(string trackingNumber, string status, CancellationToken cancellationToken = default);

    Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default);

    /// <summary>UC2: record a counter intake as a shipment scan (best effort).</summary>
    Task<bool> AddIntakeScanAsync(string trackingNumber, string location, string? notes, CancellationToken cancellationToken = default);
}

/// <summary>Staff sign-in abstraction, switched alongside the data service.</summary>
public interface IAuthService
{
    /// <summary>Signs in and returns the session, or throws <see cref="ApiServiceException"/>.</summary>
    Task<StaffSession> SignInAsync(string email, string password, CancellationToken cancellationToken = default);
}
