using System.Security.Cryptography;
using Microsoft.Extensions.Logging;

namespace ApexPost.Courier.Offline;

public sealed class FakeShipmentUploader : IShipmentUploader
{
    private readonly ILogger<FakeShipmentUploader> _logger;

    public FakeShipmentUploader(ILogger<FakeShipmentUploader> logger)
    {
        _logger = logger;
    }

    public Task<UploadResult> UploadScanAsync(ShipmentScan scan, CancellationToken cancellationToken = default)
    {
        // Simulate API call with random success/failure for testing
        var shouldSucceed = RandomNumberGenerator.GetInt32(0, 100) >= 20; // 80% success rate

        if (shouldSucceed)
        {
            _logger?.LogInformation("Fake upload succeeded for scan {ScanId} tracking {TrackingNumber}", scan.Id, scan.TrackingNumber);
            return Task.FromResult(new UploadResult { Success = true });
        }
        else
        {
            var error = "Simulated API failure";
            _logger?.LogWarning("Fake upload failed for scan {ScanId}: {Error}", scan.Id, error);
            // Simulated failures are transient so the scan stays Pending for the next sync.
            return Task.FromResult(new UploadResult { Success = false, ErrorMessage = error, IsTransient = true });
        }
    }
}
