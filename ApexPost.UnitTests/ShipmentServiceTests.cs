// AI-assisted draft (see COPILOT-LOG.md, prompt 1) - reviewed and kept.
namespace ApexPost.UnitTests;

using ApexPost.Core.Application.Interfaces;
using ApexPost.Core.Application.Services;
using ApexPost.Core.Domain;
using Moq;

/// <summary>
/// Unit tests for ShipmentService business rules. IShipmentRepository is mocked with Moq:
/// these tests prove the service's decisions and repository calls, not SQL behaviour
/// (that is covered by ApexPost.IntegrationTests against a real database).
/// </summary>
public sealed class ShipmentServiceTests
{
    private const string Tracking = "APX-12345678";

    /// <summary>Fixed clock so tests never depend on the real current time.</summary>
    private static readonly DateTimeOffset TestNow = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static Shipment NewShipment(string status = "Created") => new()
    {
        TrackingReference = Tracking,
        Status = status
    };

    private static ShipmentScan NewScan(ScanType type = ScanType.Pickup, string? tracking = null) => new()
    {
        TrackingNumber = tracking ?? Tracking,
        ScanType = type,
        CourierId = "courier-001",
        Location = "Depot A",
        ScannedAtUtc = TestNow.AddMinutes(-1)
    };

    [Fact]
    public async Task GetPagedAsync_PageZero_ThrowsBadRequest()
    {
        var service = new ShipmentService(new Mock<IShipmentRepository>().Object);

        var ex = await Assert.ThrowsAsync<BadRequestException>(() => service.GetPagedAsync(0, 20));
        Assert.Contains("page", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task GetPagedAsync_PageSizeOutOfRange_ThrowsBadRequest(int pageSize)
    {
        var service = new ShipmentService(new Mock<IShipmentRepository>().Object);

        await Assert.ThrowsAsync<BadRequestException>(() => service.GetPagedAsync(1, pageSize));
    }

    [Fact]
    public async Task GetPagedAsync_ValidArgs_DelegatesToRepository()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetPagedAsync(2, 10, "Created", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Shipment> { NewShipment() });
        var service = new ShipmentService(repo.Object);

        var result = await service.GetPagedAsync(2, 10, "Created");

        Assert.Single(result);
        repo.Verify(r => r.GetPagedAsync(2, 10, "Created", null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_DuplicateTracking_ThrowsConflict_AndNeverPersists()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment());
        var service = new ShipmentService(repo.Object);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(NewShipment()));

        repo.Verify(r => r.CreateAsync(It.IsAny<Shipment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_NewTracking_PersistsAndReturns()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Shipment?)null);
        repo.Setup(r => r.CreateAsync(It.IsAny<Shipment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Shipment s, CancellationToken _) => s);
        var service = new ShipmentService(repo.Object);

        var created = await service.CreateAsync(NewShipment());

        Assert.Equal(Tracking, created.TrackingReference);
        repo.Verify(r => r.CreateAsync(It.Is<Shipment>(s => s.TrackingReference == Tracking), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_InvalidTransition_ThrowsConflict_AndDoesNotPersist()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("Created"));
        var service = new ShipmentService(repo.Object);

        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateStatusAsync(Tracking, "Delivered"));

        repo.Verify(r => r.UpdateStatusAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_ValidTransition_PersistsAndReturnsUpdated()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("Created"));
        repo.Setup(r => r.UpdateStatusAsync(Tracking, "PickedUp", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new ShipmentService(repo.Object);

        var updated = await service.UpdateStatusAsync(Tracking, "PickedUp");

        Assert.Equal("PickedUp", updated.Status);
        repo.Verify(r => r.UpdateStatusAsync(Tracking, "PickedUp", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_MissingShipment_ThrowsNotFound()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Shipment?)null);
        var service = new ShipmentService(repo.Object);

        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateStatusAsync(Tracking, "PickedUp"));
    }

    [Theory]
    [InlineData("PickedUp")]
    [InlineData("Delivered")]
    public async Task DeleteAsync_NonCreatedStatus_ThrowsConflict(string status)
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment(status));
        var service = new ShipmentService(repo.Object);

        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(Tracking));

        repo.Verify(r => r.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_CreatedStatus_DelegatesToRepository()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("Created"));
        repo.Setup(r => r.DeleteAsync(Tracking, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new ShipmentService(repo.Object);

        await service.DeleteAsync(Tracking);

        repo.Verify(r => r.DeleteAsync(Tracking, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadScansAsync_DuplicateScanId_SkippedNotRejected()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("PickedUp"));
        var existing = NewScan(ScanType.InTransit);
        repo.Setup(r => r.GetScanByIdAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        var service = new ShipmentService(repo.Object);

        var outcome = await service.UploadScansAsync(Tracking, new[] { existing });

        Assert.Equal(0, outcome.Accepted);
        Assert.Equal(1, outcome.DuplicatesSkipped);
        Assert.Equal(0, outcome.Rejected);
        repo.Verify(r => r.AddScanAsync(It.IsAny<ShipmentScan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UploadScansAsync_TrackingMismatch_RejectedWithReason()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("Created"));
        repo.Setup(r => r.GetScanByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ShipmentScan?)null);
        var service = new ShipmentService(repo.Object);
        var wrongTracking = NewScan(tracking: "APX-99999999");

        var outcome = await service.UploadScansAsync(Tracking, new[] { wrongTracking });

        Assert.Equal(1, outcome.Rejected);
        Assert.Equal("tracking_number_mismatch", outcome.Rejections.Single().Reason);
        repo.Verify(r => r.AddScanAsync(It.IsAny<ShipmentScan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UploadScansAsync_FutureScan_RejectedWithReason()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("Created"));
        repo.Setup(r => r.GetScanByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ShipmentScan?)null);
        var service = new ShipmentService(repo.Object, new FixedTimeProvider(TestNow));
        var future = new ShipmentScan
        {
            TrackingNumber = Tracking,
            ScanType = ScanType.Pickup,
            CourierId = "courier-001",
            Location = "Depot A",
            ScannedAtUtc = TestNow.AddHours(1)
        };

        var outcome = await service.UploadScansAsync(Tracking, new[] { future });

        Assert.Equal(1, outcome.Rejected);
        Assert.Equal("scan_time_in_future", outcome.Rejections.Single().Reason);
    }

    [Fact]
    public async Task UploadScansAsync_ValidPickup_AcceptedAndPersisted()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("Created"));
        repo.Setup(r => r.GetScanByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ShipmentScan?)null);
        repo.Setup(r => r.UpdateStatusAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new ShipmentService(repo.Object);

        var outcome = await service.UploadScansAsync(Tracking, new[] { NewScan() });

        Assert.Equal(1, outcome.Accepted);
        repo.Verify(r => r.AddScanAsync(It.IsAny<ShipmentScan>(), It.IsAny<CancellationToken>()), Times.Once);
        repo.Verify(r => r.UpdateStatusAsync(Tracking, "PickedUp", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadScansAsync_MoreThan200Scans_ThrowsBadRequest()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("OutForDelivery"));
        var service = new ShipmentService(repo.Object);
        var scans = Enumerable.Range(0, 201).Select(_ => NewScan(ScanType.InTransit)).ToList();

        await Assert.ThrowsAsync<BadRequestException>(() => service.UploadScansAsync(Tracking, scans));
    }

    [Fact]
    public async Task UploadScansAsync_Exactly200Scans_DoesNotThrow()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewShipment("OutForDelivery"));
        repo.Setup(r => r.GetScanByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ShipmentScan?)null);
        repo.Setup(r => r.UpdateStatusAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new ShipmentService(repo.Object);
        var scans = Enumerable.Range(0, ShipmentService.MaxScansPerBatch)
            .Select(_ => NewScan(ScanType.InTransit)).ToList();

        var outcome = await service.UploadScansAsync(Tracking, scans);

        Assert.Equal(ShipmentService.MaxScansPerBatch, outcome.Accepted);
    }

    [Fact]
    public async Task UploadScansAsync_MissingShipment_ThrowsNotFound()
    {
        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetByTrackingNumberAsync(Tracking, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Shipment?)null);
        var service = new ShipmentService(repo.Object);

        await Assert.ThrowsAsync<NotFoundException>(() => service.UploadScansAsync(Tracking, new[] { NewScan() }));
    }

    [Fact]
    public async Task GetLatestScansAsync_EmptyInput_ReturnsEmpty_WithoutRepositoryCall()
    {
        var repo = new Mock<IShipmentRepository>(MockBehavior.Strict);
        var service = new ShipmentService(repo.Object);

        var result = await service.GetLatestScansAsync(Array.Empty<string>());

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetLatestScansAsync_MultipleShipments_SingleRepositoryCall()
    {
        // Regression coverage for the N+1 fix in ShipmentsV2Controller.GetShipments:
        // one page of shipments must cost ONE scan lookup, not one per shipment.
        var trackingNumbers = new[] { "APX-00000001", "APX-00000002", "APX-00000003" };
        var latest = new Dictionary<string, ShipmentScan>
        {
            ["APX-00000001"] = NewScan(ScanType.InTransit, "APX-00000001"),
            ["APX-00000003"] = NewScan(ScanType.Delivered, "APX-00000003")
        };

        var repo = new Mock<IShipmentRepository>();
        repo.Setup(r => r.GetLatestScansAsync(
                It.Is<IReadOnlyCollection<string>>(c => c.Count == 3),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(latest);
        var service = new ShipmentService(repo.Object);

        var result = await service.GetLatestScansAsync(trackingNumbers);

        Assert.Equal(2, result.Count);
        Assert.Equal(ScanType.InTransit, result["APX-00000001"].ScanType);
        Assert.Equal(ScanType.Delivered, result["APX-00000003"].ScanType);
        // Shipments without scans are simply absent - the caller maps null.
        Assert.False(result.ContainsKey("APX-00000002"));

        // Exactly one repository call for the whole batch (no per-shipment lookups).
        repo.Verify(r => r.GetLatestScansAsync(
            It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Once);
        repo.Verify(r => r.GetLatestScanAsync(
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
