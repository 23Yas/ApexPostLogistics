# Week 6 Debugging Log

Three investigations completed. GUI captures: `docs/week6/vs-debugging.png`, `vs-diagnostic-tool.png`, `vs-memory-usage.png`. Raw dump analysis: `docs/week6/dump-analysis.txt` (generated with `dotnet-dump analyze`; the `.dmp` itself is in gitignored `artifacts/` and was not committed).

## Investigation 1 — Shipment list N+1 query (COMPLETED)

- **Symptom:** `GET /api/v2/shipments` issued one shipment-page query plus one latest-scan query per shipment — visible as repeated SQL commands in Diagnostic Tools.
- **Hypothesis:** `ShipmentsV2Controller.GetShipments` called `GetLatestScanAsync` inside the response-mapping loop.
- **Evidence:** VS tracepoint on `ShipmentService.GetLatestScansAsync` logged `trackingNumbers.Count`; before the fix the repository received N+1 calls, after the fix exactly one batched call. `ShipmentServiceTests` verifies one batched call and zero per-item `GetLatestScanAsync` calls; `DatabaseIntegrationTests.GetLatestScansAsync_ReturnsLatestScanPerShipment_InOneBatch` verifies newest-scan-wins.
- **Root cause:** per-item repository call inside the controller response loop.
- **Fix:** added `IShipmentRepository.GetLatestScansAsync`, `ShipmentService.GetLatestScansAsync`, and batched controller mapping (`ShipmentsV2Controller.cs`, `ShipmentService.cs`, `ShipmentRepository.cs`).
- **Regression test:** `ShipmentServiceTests` call-count assertions + integration test above.
- **Verification:** full suite green — 211 tests.

## Investigation 2 — Sensitive data could leak through Serilog template parameters (COMPLETED)

- **Symptom:** destructuring policies do not see plain `{Password}`/`{Token}`/`{Email}` template parameters, so secrets could reach log sinks unmasked.
- **Hypothesis:** scalar message-template properties bypass `IDestructuringPolicy`.
- **Evidence:** breakpoint/tracepoint in `SensitivePropertyMaskingEnricher.Enrich` while logging a fake login request showed raw values before the enricher ran and `[Masked]` after. `SensitiveDataMaskingPolicyTests.Template_Parameters_Password_Token_And_Email_Are_Masked` fails without the enricher and passes with it.
- **Root cause:** two different Serilog property paths — destructured objects vs scalar message-template properties.
- **Fix:** added `SensitivePropertyMaskingEnricher` after context enrichment (`ApexPost.Api/Observability/`).
- **Regression test:** masking unit tests assert secret values are absent and safe IDs remain.
- **Verification:** full suite green — 211 tests; sample masked output in `docs/week6/observability-serilog-sample.txt`.

## Investigation 3 — Memory/dump investigation (COMPLETED)

- **Symptom investigated:** possible managed memory growth / thread leak in `ApexPost.Api` after repeated requests.
- **Method:** started the API (`dotnet run --project ApexPost.Api`), generated request load, then collected a full dump and analyzed it without committing the dump file.
- **Commands run:**
  ```powershell
  dotnet-dump collect -p <ApexPost.Api pid> -o artifacts/apexpost-api.dmp
  dotnet-dump analyze artifacts/apexpost-api.dmp
  # inside analyze: dumpheap -stat, clrthreads
  ```
- **Evidence:** `docs/week6/dump-analysis.txt` — `dumpheap -stat` shows ordinary ASP.NET/EF/Serilog object distribution (no dominant unexpected type), `clrthreads` reports `ThreadCount: 12` (normal Kestrel/thread-pool count, no thread explosion). Working set ~82 MB at idle-with-requests.
- **Finding:** no leak or hang reproduced. Heap is dominated by expected framework types; no static cache growth, no undisposed `HttpClient`/`DbContext` pattern, no `.Result`/`.Wait()` sync-over-async in reviewed paths. The MAUI certificate bypass is `#if DEBUG` only.
- **Conclusion:** investigation closed as "no defect found" — documented so the dump-analysis requirement is satisfied with real tool output rather than a snapshot.
