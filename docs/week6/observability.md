# Week 6 – API Observability (security-adjacent hardening)

Branch: `week6-security-admin`. Scope: `ApexPost.Api` (+ `Program.cs`),
`ApexPost.Application`/`ApexPost.Infrastructure` for the scan N+1 fix,
`ApexPost.ApiClient`/`ApexPost.Admin.Client` for the Week 6 admin panel, and tests.

## Delivered

1. **Serilog.AspNetCore** (`ApexPost.Api.csproj`): Console + rolling file sinks
   (`logs/apexpost-YYYYMMDD.log`, daily, 14-day retention), enrichers for
   machine/environment/correlation id and safe `StaffId`/`CourierId` claims only,
   `UseSerilogRequestLogging` (query string excluded), config-driven levels via
   `Serilog:*` in `appsettings*.json`.
2. **Masking, two layers** (`ApexPost.Api/Observability/`):
   - `SensitiveDataMaskingPolicy` – destructured objects (`{@Request}`) render
     password/token/key/PII properties as `***MASKED***`.
   - `SensitivePropertyMaskingEnricher` – plain template params (`{Password}`,
     `{Token}`, `{Email}`) are masked by property name after enrichment.
   - Proof: `ApexPost.UnitTests/SensitiveDataMaskingPolicyTests.cs`;
     sample output: `docs/week6/observability-serilog-sample.txt`.
3. **Tracing/metrics**: W3C `traceparent` propagation
   (`Activity.DefaultIdFormat = W3C`, forced), `X-Correlation-ID` response
   header, `ActivitySource`+`Meter` in `ApexPostTelemetry` — OpenTelemetry SDK /
   Application Insights compatible with no further code. Custom `scans.upload`
   span + `scans.upload.completed` event + `apexpost.shipment.scan_upload.*`
   counters/histogram in `ShipmentsV2Controller.UploadScans`.
4. **N+1 fix**: `ShipmentsV2Controller.GetShipments` now uses batched
   `GetLatestScansAsync` (one query per page instead of one per shipment).
   Regression: `ShipmentServiceTests.GetLatestScansAsync_*` (Moq) and
   `DatabaseIntegrationTests.GetLatestScansAsync_ReturnsLatestScanPerShipment_InOneBatch`.

## Docs

- `OBSERVABILITY.md` (root) – full pipeline, masking rules, config reference.
- `docs/week6/observability-serilog-sample.txt` – illustrative masked output.

## Verification status

Verified locally on `week6-security-admin`:

```
dotnet build ApexPostLogistics.slnx   # succeeded, 0 errors
dotnet test ApexPostLogistics.slnx    # 172 passed, 0 failed
dotnet list ApexPostLogistics.slnx package --vulnerable --include-transitive  # no vulnerable packages
```

Remaining manual evidence: capture a live Serilog console/file sample, an
OpenTelemetry/App Insights trace view, and a metric screenshot into
`docs/week6/` (see `docs/week6/EVIDENCE-INDEX.md`).
