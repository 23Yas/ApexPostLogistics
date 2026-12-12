using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ApexPost.Api.Observability;

/// <summary>
/// OpenTelemetry-compatible instrumentation for ApexPost.Api.
/// <see cref="Source"/> is a standard <see cref="ActivitySource"/> and
/// <see cref="Meter"/> a standard <see cref="Meter"/>: any OpenTelemetry SDK
/// (or Application Insights agent) can subscribe to them without code changes.
/// All spans use the W3C traceparent format (enforced in Program.cs), so traces
/// propagate across service boundaries automatically.
/// </summary>
public static class ApexPostTelemetry
{
    /// <summary>Instrumentation scope name shared by traces and metrics.</summary>
    public const string InstrumentationName = "ApexPost.Api";

    /// <summary>ActivitySource for custom spans (e.g. scan batch uploads).</summary>
    public static readonly ActivitySource Source = new(InstrumentationName, "1.0.0");

    /// <summary>Meter for custom metrics.</summary>
    private static readonly Meter Meter = new(InstrumentationName, "1.0.0");

    /// <summary>Counts scan-upload batches, tagged by outcome. Unit: batches.</summary>
    public static readonly Counter<long> ScanUploadBatches =
        Meter.CreateCounter<long>(
            "apexpost.shipment.scan_upload.batches",
            unit: "batches",
            description: "Scan upload batches processed by the API");

    /// <summary>Counts individual scans accepted/duplicated/rejected per batch. Unit: scans.</summary>
    public static readonly Counter<long> ScanUploadScans =
        Meter.CreateCounter<long>(
            "apexpost.shipment.scan_upload.scans",
            unit: "scans",
            description: "Individual scans in upload batches by result");

    /// <summary>Histogram of scan batch sizes. Unit: scans.</summary>
    public static readonly Histogram<double> ScanUploadBatchSize =
        Meter.CreateHistogram<double>(
            "apexpost.shipment.scan_upload.batch_size",
            unit: "scans",
            description: "Number of scans per upload batch");

    /// <summary>
    /// Records the outcome of a scan upload batch on the ambient Activity
    /// (span) and the Meter (metrics). Call inside the upload action after the
    /// service returns; tags deliberately exclude recipient PII.
    /// </summary>
    public static void RecordScanUpload(
        Activity? activity,
        string trackingNumber,
        string? courierId,
        int batchSize,
        int accepted,
        int duplicatesSkipped,
        int rejected)
    {
        ScanUploadBatches.Add(1);
        ScanUploadScans.Add(accepted, new KeyValuePair<string, object?>("result", "accepted"));
        ScanUploadScans.Add(duplicatesSkipped, new KeyValuePair<string, object?>("result", "duplicate"));
        ScanUploadScans.Add(rejected, new KeyValuePair<string, object?>("result", "rejected"));
        ScanUploadBatchSize.Record(batchSize);

        if (activity is null)
        {
            return;
        }

        activity.SetTag("shipment.tracking_number", trackingNumber);
        if (!string.IsNullOrEmpty(courierId))
        {
            activity.SetTag("courier.id", courierId); // operational id only - not PII
        }
        activity.SetTag("scans.batch_size", batchSize);
        activity.SetTag("scans.accepted", accepted);
        activity.SetTag("scans.duplicates", duplicatesSkipped);
        activity.SetTag("scans.rejected", rejected);
        activity.AddEvent(new ActivityEvent(
            "scans.upload.completed",
            tags: new ActivityTagsCollection
            {
                { "batch_size", batchSize },
                { "accepted", accepted },
                { "duplicates_skipped", duplicatesSkipped },
                { "rejected", rejected }
            }));
    }
}
