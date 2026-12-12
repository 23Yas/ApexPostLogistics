# Observability – ApexPost Logistics API

Week 6 implementation: structured logging (Serilog), W3C distributed tracing,
OpenTelemetry-compatible metrics, and provable secret/PII masking.

## Logging pipeline (Serilog.AspNetCore)

Configured in `ApexPost.Api/Program.cs` (`builder.Host.UseSerilog`).

| Piece | Where | Notes |
|---|---|---|
| Console sink | code (`WriteTo.Console`) | Human-readable template with timestamp, level, correlation id, machine, environment |
| Rolling file sink | code (`WriteTo.File`) | `logs/apexpost-.log`, daily rolling, 14-day retention (configurable via `Serilog:File:*`) |
| Minimum levels | `appsettings*.json` → `Serilog:MinimumLevel(:Override)` | `Microsoft.*`/`System` default to Warning; Development raises Default to Debug |
| Request logging | `app.UseSerilogRequestLogging()` | One event per request: method, path (**query string excluded**), status, elapsed. Level via `Serilog:RequestLogging:MinimumLevel` (default Information, exceptions → Error) |
| Enrichers | `ApexPost.Api/Observability/ApexPostLogEnricher.cs` | `Environment`, `MachineName`, `CorrelationId` (W3C trace id → `TraceIdentifier` fallback), `StaffId`/`CourierId` claims only, `PartnerApiKeyPresent` (boolean, never the key) |
| Masking | `SensitiveDataMaskingPolicy` + `SensitivePropertyMaskingEnricher` | see below |

## Secret & PII masking (defence in depth)

Two independent mechanisms guarantee credentials never reach a sink:

1. **`SensitiveDataMaskingPolicy`** (`IDestructuringPolicy`) – any object logged
   with `{@...}` that has a property whose name matches the sensitive list
   (`password`, `token`, `secret`, `key`, `authorization`, `credential`,
   `connectionstring`, `ssn`, `creditcard`, `cvv`, `pin`, `salt`, `email`,
   `phone`, `mobile`, `address`, `recipientname`, `firstname`, `lastname`,
   `fullname`, `username`, `staffname`, `couriername`, `contactname`,
   `dateofbirth`, `dob`, `signature`, …) is rendered with that property set to
   `***MASKED***`. Safe fields (`CourierId`, `StaffId`, `TrackingNumber`,
   `BranchCode`, …) remain visible for correlation.
2. **`SensitivePropertyMaskingEnricher`** (`ILogEventEnricher`) – plain
   message-template parameters (`{Password}`, `{Token}`, `{Email}`) bypass
   destructuring, so any top-level log property whose *name* matches the same
   rules is rewritten to `***MASKED***` after enrichment. A small allowlist
   (`CorrelationId`, `MachineName`, `StaffId`, `CourierId`,
   `PartnerApiKeyPresent`, …) keeps our own operational properties visible even
   when a name coincidentally contains a sensitive fragment.

Proof: `ApexPost.UnitTests/SensitiveDataMaskingPolicyTests.cs` logs a real
`LoginRequest`, `LoginResponse`, `Staff` (incl. `PasswordHash`) and template
parameters, asserting secrets/PII are absent and safe IDs survive. A rendered
sample is in `docs/week6/observability-serilog-sample.txt`.

Residual rule for contributors: never interpolate raw secrets into message
templates under innocuous names (e.g. `{Data}`) — masking is name-based.
Request bodies are never logged by the framework middleware.

## Telemetry (OpenTelemetry)

`Program.cs` registers the OpenTelemetry SDK with:

- `AddAspNetCoreInstrumentation()` — requests, exceptions and ASP.NET Core metrics.
- `AddHttpClientInstrumentation()` — outbound HTTP dependencies.
- `AddSqlClientInstrumentation()` — SQL Server dependency spans.
- `AddSource(ApexPostTelemetry.InstrumentationName)` / `AddMeter(...)` — the custom `scans.upload` span plus `apexpost.shipment.scan_upload.*` metrics.

Development default: console exporter for local trace/metric evidence. Set `OpenTelemetry:OtlpEndpoint` (for example `http://localhost:4317`) to export traces/metrics to an OTLP collector, Jaeger, Aspire Dashboard or an Application Insights gateway without code changes. W3C `traceparent`/`tracestate` propagation is enabled globally, so Admin → API → SQL shares one trace ID.

## Tracing (W3C / OpenTelemetry-compatible)

- `Activity.DefaultIdFormat = W3C` + `ForceDefaultIdFormat = true` in
  `Program.cs`: ASP.NET Core honours inbound `traceparent`/`tracestate`
  headers and propagates the trace on outbound `HttpClient` calls
  automatically. Every response echoes `X-Correlation-ID`.
- `ApexPost.Api/Observability/ApexPostTelemetry.cs` exposes a standard
  `ActivitySource` (`ApexPost.Api`) and `Meter`; the OpenTelemetry SDK above
  subscribes to both.
- Custom span `scans.upload` in `ShipmentsV2Controller.UploadScans`, plus
  events/tags and metrics `apexpost.shipment.scan_upload.*` (batches counter,
  scans-by-result counter, batch-size histogram). Tags carry only the tracking
  number and courier id — no recipient PII.

## Configuration reference

```jsonc
// appsettings.json
"Serilog": {
  "MinimumLevel": { "Default": "Information",
    "Override": { "Microsoft": "Warning", "Microsoft.AspNetCore": "Warning",
                  "Microsoft.EntityFrameworkCore": "Warning", "System": "Warning" } },
  "RequestLogging": { "MinimumLevel": "Information" },
  "File": { "Path": "logs/apexpost-.log", "RetainedFileCountLimit": 14 }
}
```

Environment overrides: `Serilog__MinimumLevel__Default`, `Serilog__File__Path`,
etc. Logs are written to `ApexPost.Api/logs/` relative to the content root.

## N+1 fix (ShipmentsV2Controller.GetShipments)

`GetShipments` previously called `GetLatestScanAsync` once per shipment
(≤50 queries/page). It now calls the new batched
`IShipmentRepository.GetLatestScansAsync` / `ShipmentService.GetLatestScansAsync`
(single `WHERE TrackingNumber IN (...)` query ordered by `ScannedAtUtc DESC`).
Regression coverage: `ShipmentServiceTests.GetLatestScansAsync_*` (Moq:
exactly one repository call, `GetLatestScanAsync` never called) and
`DatabaseIntegrationTests.GetLatestScansAsync_ReturnsLatestScanPerShipment_InOneBatch`
(real SQL Server: newest scan wins, scan-less shipments omitted).
