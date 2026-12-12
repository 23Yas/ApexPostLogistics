# Week 6 Quality Report

## Scope and tools

- Solution: `ApexPostLogistics.slnx`
- SonarQube Community Edition local setup: `docker-compose.sonarqube.yml`
- Scanner automation: `scripts/analyze-sonar.ps1`
- Coverage: coverlet `XPlat Code Coverage` → Cobertura → ReportGenerator OpenCover (`coverage.opencover.xml`)
- .NET analyzers: `Microsoft.CodeAnalysis.NetAnalyzers` referenced by production/test projects
- Package audit: `dotnet list ApexPostLogistics.slnx package --vulnerable --include-transitive`

## Current verified local results

| Check | Result |
|---|---|
| `dotnet build ApexPostLogistics.slnx` | Succeeded, 0 errors |
| `dotnet test ApexPostLogistics.slnx` | 172 passed, 0 failed (112 unit, 48 integration, 12 BDD) |
| NuGet vulnerable-package scan | 0 vulnerable packages |
| Security headers regression | `BlazorApiIntegrationTests.HealthEndpoint_AllowsBlazorOrigin` asserts CSP/XCTO/XFO/Referrer-Policy |
| Product authorization regression | `BlazorApiIntegrationTests.Products_Write_RequiresAdminRole` |

## Quality-gate definition to apply in SonarQube

Create or edit the quality gate in SonarQube UI (`Quality Gates → New`) with conditions equivalent to:

- `New Code` coverage ≥ 70%
- No `Blocker` or `Critical` issues on new code
- `Security Hotspots Reviewed` = 100%
- Optional stricter local gate: overall coverage ≥ current measured coverage and no new vulnerabilities

The Week 6 fixes already satisfy the security intent of this gate: vulnerable packages removed, API security headers added, product writes admin-only, sensitive logging masked, and N+1 query removed.

## Required Sonar baseline/final evidence

The Sonar dashboard itself requires running the local SonarQube container and web UI. Run:

```powershell
docker compose -f docker-compose.sonarqube.yml up -d
# wait for http://localhost:9000 to report UP
$env:SONAR_TOKEN = "<token created in SonarQube UI>"
.\scripts\analyze-sonar.ps1 -SonarToken $env:SONAR_TOKEN
```

Capture and save these screenshots under `docs/week6/`:

- `sonar-baseline-dashboard.png`
- `sonar-baseline-quality-gate.png`
- `sonar-after-dashboard.png`
- `sonar-after-quality-gate.png`
- `sonar-coverage.png`
- `sonar-security-hotspots.png`

Record in this report after the run: quality gate result, bugs, vulnerabilities, security hotspots, code smells, coverage, duplications, technical debt and debt ratio. Do not invent values; paste the actual Sonar numbers here.

## Code smells / complexity work completed

| Fix | Evidence |
|---|---|
| Removed N+1 latest-scan lookup in shipment list | `ShipmentsV2Controller.GetShipments`, `ShipmentService.GetLatestScansAsync`, `ShipmentRepository.GetLatestScansAsync`, unit + integration tests |
| Added security headers middleware to API | `Program.cs`, integration assertion |
| Restricted product writes to Admin | `ProductsController`, `Products_Write_RequiresAdminRole` |
| Added typed admin client coverage for list/search/CRUD/errors | `ApexApiClient.cs`, `ApexAdminClientTests.cs` |
| Added sensitive-data masking tests | `SensitiveDataMaskingPolicyTests.cs` |
| Removed vulnerable transitive packages | NuGet scan now reports zero vulnerable packages |

## Suppressions / false positives

No Sonar suppressions have been committed yet. If Sonar reports issues in generated/vendor code (`wwwroot/lib`, migrations, generated clients), document the exact rule/resource and reason here rather than editing generated files.
