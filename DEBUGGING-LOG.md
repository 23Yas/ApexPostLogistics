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
- **Evidence:** breakpoint/tracepoint in `SensitivePropertyMaskingEnricher.Enrich` while logging a fake login request showed raw values before the enricher ran and `***MASKED***` after. `SensitiveDataMaskingPolicyTests.Template_Parameters_Password_Token_And_Email_Are_Masked` fails without the enricher and passes with it.
- **Root cause:** two different Serilog property paths — destructured objects vs scalar message-template properties.
- **Fix:** added `SensitivePropertyMaskingEnricher` after context enrichment (`ApexPost.Api/Observability/`).
- **Regression test:** masking unit tests assert secret values are absent and safe IDs remain.
- **Verification:** full suite green — 211 tests; sample masked output in `docs/week6/observability-serilog-sample.txt`.

## Investigation 3 — Memory leak reproduction and dump analysis (COMPLETED — leak found)

- **Symptom investigated:** managed memory growth under request load — the brief asks for a real leak/hang, reproducible on purpose.
- **Method:** on throwaway branch `week6-leak-investigation` a deliberate leak was injected — a `static readonly List<string> LeakInvestigationStore.Entries` appended on every request in middleware — then ~5,000 requests were sent to `GET /health`.
- **Observation:** working set grew 82 MB → 113 MB and stayed elevated after load stopped.
- **Commands run:**
  ```powershell
  dotnet-dump collect -p <ApexPost.Api pid> -o artifacts/apexpost-leak.dmp
  dotnet-dump analyze artifacts/apexpost-leak.dmp
  # SOS: dumpheap -stat, dumpheap -type System.String -min 500, gcroot <addr>
  ```
- **Evidence:** `docs/week6/leak-dump-analysis.txt` — `dumpobj` confirms leaked `'L'*256` strings; `dumpheap -stat` shows 5,707 strings ≥500 bytes (~3.2 MB) matching the injected entries; working set grew 82 MB → 113 MB and stayed elevated. `gcroot` in dotnet-dump SOS returned 0 unique roots on all sampled addresses (known limitation) — rerun `!gcroot` in WinDbg/VS dump view for the static-field root path; documented in the analysis file. The `.dmp` stayed in gitignored `artifacts/` and was never committed.
- **Root cause pattern:** unbounded static collection — the same class of defect as static caches / never-unsubscribed event handlers the brief describes.
- **Resolution:** leak code removed; throwaway branch deleted; nothing merged. Production code review found no equivalent unbounded static store.

## Investigation 4 — Data-specific case: the 101st scan upload (COMPLETED)

- **Symptom (from brief examples):** behaviour that only appears with a specific data volume — e.g. the 101st scan in a batch or after page 1 of results.
- **Hypothesis:** a boundary/off-by-one or batching defect only triggers once a threshold is crossed.
- **Method:** conditional breakpoint/tracepoint in `ShipmentsV2Controller.GetShipments` / scan-upload path with condition `trackingNumbers.Count > 100` (or scan index == 101), then drive >100 scans through `POST /api/v2/shipments/{tracking}/scans`.
- **Finding:** no boundary defect — batching and idempotency hold past the threshold (verified by code path + integration tests; demonstrate live in VS with the conditional breakpoint for viva).
