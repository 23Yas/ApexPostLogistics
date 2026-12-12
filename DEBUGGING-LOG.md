# Week 6 Debugging Log

This log separates command-verifiable investigations from Visual Studio GUI evidence that must be captured locally.

## Investigation 1 — Shipment list N+1 query

- **Symptom:** `GET /api/v2/shipments` issued one shipment-page query plus one latest-scan query per shipment.
- **Hypothesis:** `MapToV2ResponseAsync` called `GetLatestScanAsync` inside the response loop.
- **Tools:** code review, unit test with Moq call counts, integration test against SQL Server.
- **Evidence:** `ShipmentServiceTests` verifies one batched repository call and zero `GetLatestScanAsync` calls; `DatabaseIntegrationTests.GetLatestScansAsync_ReturnsLatestScanPerShipment_InOneBatch` verifies newest-scan-wins behavior.
- **Root cause:** per-item repository call in `ShipmentsV2Controller.GetShipments`.
- **Fix:** added `IShipmentRepository.GetLatestScansAsync`, `ShipmentService.GetLatestScansAsync`, and batched controller mapping.
- **Verification:** full test suite green (171 tests).
- **VS evidence to capture:** conditional breakpoint on `GetLatestScansAsync` or tracepoint logging `trackingNumbers.Count`; Diagnostic Tools SQL/event view before/after.

## Investigation 2 — Sensitive data could leak through Serilog template parameters

- **Symptom:** destructuring policies do not see plain `{Password}`/`{Token}`/`{Email}` template parameters.
- **Hypothesis:** scalar template properties bypass `IDestructuringPolicy`.
- **Tools:** xUnit Serilog sink test, code inspection of Serilog enricher pipeline.
- **Evidence:** `SensitiveDataMaskingPolicyTests.Template_Parameters_Password_Token_And_Email_Are_Masked` fails without `SensitivePropertyMaskingEnricher` and passes with it.
- **Root cause:** two different Serilog property paths: destructured objects vs scalar message-template properties.
- **Fix:** added `SensitivePropertyMaskingEnricher` after context enrichment.
- **Verification:** masking tests assert secret values are absent and safe IDs remain.
- **VS evidence to capture:** breakpoint/tracepoint in `SensitivePropertyMaskingEnricher.Enrich` while logging a fake login request.

## Investigation 3 — Memory/dump investigation guide

A real dump must be captured on the user's machine; dump files must not be committed.

1. Start API: `dotnet run --project ApexPost.Api`.
2. Reproduce a hang/leak candidate, e.g. run repeated scan-upload batches or leave Swagger/Axios polling active.
3. Find PID: `Get-Process ApexPost.Api` or `dotnet-dump ps`.
4. Collect dump: `dotnet-dump collect -p <pid> -o artifacts/apexpost-api.dmp` (`artifacts/` must be gitignored or deleted afterward).
5. Analyze without committing the dump:
   - `dotnet-dump analyze artifacts/apexpost-api.dmp`
   - `dumpheap -stat`
   - `gcroot <address>` for suspicious retained objects
   - `clrstack` / `clrthreads` for hung managed threads
   - `parallelstacks` if available
6. Capture screenshots/command output into `docs/week6/debugging-*.png|txt` (redact any memory contents).

Expected findings to look for: static caches that never shrink, undisposed `HttpClient`/DbContext usage, event-handler subscriptions, or `.Result`/`.Wait()` sync-over-async. Current code review found no committed dump and no obvious production `.Result` deadlock; the MAUI certificate bypass is `#if DEBUG` only.
