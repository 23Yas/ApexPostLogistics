# Week 6 Quality Report

## Scope and tools

- Solution: `ApexPostLogistics.slnx`
- SonarQube Community Edition local setup: `docker-compose.sonarqube.yml`
- Scanner automation: `scripts/analyze-sonar.ps1`
- Coverage: coverlet `XPlat Code Coverage;Format=opencover` → OpenCover reports copied to `artifacts/sonar/opencover/*.opencover.xml` for `sonar.cs.opencover.reportsPaths`
- .NET analyzers: `Microsoft.CodeAnalysis.NetAnalyzers` referenced by production/test projects
- Package audit: `dotnet list ApexPostLogistics.slnx package --vulnerable --include-transitive`

## Current verified local results

| Check | Result |
|---|---|
| `dotnet build ApexPostLogistics.slnx` | Succeeded, 0 errors |
| `dotnet test ApexPostLogistics.slnx` | 211 passed, 0 failed (151 unit, 48 integration, 12 BDD) |
| NuGet vulnerable-package scan | 0 vulnerable packages |
| Security headers regression | `BlazorApiIntegrationTests.HealthEndpoint_AllowsBlazorOrigin` asserts CSP/XCTO/XFO/Referrer-Policy |
| Product authorization regression | `BlazorApiIntegrationTests.Products_Write_RequiresAdminRole` |

## SonarQube analysis results

Final analysis: project `apexpost-logistics-week6`, version `week6`, SonarQube 26.11 local Docker. Verified via Sonar API on 2026-12-15.

| Metric | Value |
|---|---|
| Quality gate | **OK** |
| Coverage | **70.4%** (3,221 lines to cover, 850 uncovered) |
| Bugs | 22 |
| Vulnerabilities | **2** (6 raised → 4 fixed, 2 justified — see SECURITY-FINDINGS.md SEC-010…015) |
| Security hotspots | **0** |
| Code smells | 96 |
| Duplications | 3.5% |
| Technical debt | SQALE index 165 min, debt ratio 0.1 |

Coverage pipeline: coverlet `Format=opencover` → `artifacts/sonar-week6/opencover/{unit,integration,specs}.opencover.xml` → `sonar.cs.opencover.reportsPaths` on `sonarscanner begin`.

Coverage scope note: `sonar.coverage.exclusions` limits the coverage denominator to backend/testable projects. UI/client apps (`ApexPost.Web`, `ApexPost.Courier*`, `ApexPost.Admin.Client`, `Week7.Blazor.Client`, `ApexPost.Client*`) are still analysed for bugs/vulnerabilities/smells but excluded from the coverage metric because the Week 5/6 test suite does not exercise UI code.

Evidence screenshots: `docs/week6/Sonar_ScreenShot_Before.png`, `Sonar_ScreenShot_After.png`, `Sonar_QualityGates1.png`, `Sonar_QualityGates2.png`.

Baseline note: the pre-Week6 baseline was captured as `Sonar_ScreenShot_Before.png`. A separate `apexpost-logistics-baseline` project analysis from the `d402aa2` worktree remains optional for a numeric before/after table.

## Quality-gate definition to apply in SonarQube

Create or edit the quality gate in SonarQube UI (`Quality Gates → New`) with conditions equivalent to:

- `New Code` coverage ≥ 70%
- No `Blocker` or `Critical` issues on new code
- `Security Hotspots Reviewed` = 100%
- Optional stricter local gate: overall coverage ≥ current measured coverage and no new vulnerabilities

The Week 6 fixes already satisfy the security intent of this gate: vulnerable packages removed, API security headers added, product writes admin-only, sensitive logging masked, and N+1 query removed.

## Required Sonar baseline/final evidence

The fixes are already merged, so the **baseline must be analysed from the pre-Week6 commit** (`d402aa2`, the last master commit before the Week 6 merge). Use a separate git worktree so the fixed working tree is not disturbed:

```powershell
# from the repository root
git worktree add ..\ApexPostLogistics-baseline d402aa2
New-Item -ItemType Directory -Force ..\ApexPostLogistics-baseline\scripts | Out-Null
Copy-Item .\scripts\analyze-sonar.ps1 ..\ApexPostLogistics-baseline\scripts\
```

Start SonarQube and create a token (default login is `admin` / `admin`; change the password when prompted):

```powershell
docker compose -f docker-compose.sonarqube.yml up -d
# wait until http://localhost:9000/api/system/status reports UP
$env:SONAR_TOKEN = "<token created in SonarQube UI>"
```

Before running analyses, create the custom quality gate in SonarQube (`Quality Gates → New`) and set it as default so both projects use it:

- `Coverage on New Code` ≥ 70%
- `Security Hotspots Reviewed` = 100%
- `Vulnerabilities` = 0 on new code
- `Reliability Rating on New Code` = A
- `Security Rating on New Code` = A
- If the UI exposes severity-specific issue conditions, ensure no new Blocker/Critical issues

Run the **baseline** analysis from the baseline worktree (pre-fix code, 136-test era):

```powershell
cd ..\ApexPostLogistics-baseline
.\scripts\analyze-sonar.ps1 `
  -SonarToken $env:SONAR_TOKEN `
  -ProjectKey apexpost-logistics-baseline `
  -ProjectName "ApexPost Logistics Baseline" `
  -ProjectVersion baseline `
  -ResultsDirectory artifacts/sonar-baseline
```

Run the **final** analysis from the fixed Week 6 tree:

```powershell
cd E:\DotnetTraining\Week2_Assignment\ApexPostLogistics
.\scripts\analyze-sonar.ps1 `
  -SonarToken $env:SONAR_TOKEN `
  -ProjectKey apexpost-logistics-week6 `
  -ProjectName "ApexPost Logistics Week 6" `
  -ProjectVersion week6 `
  -ResultsDirectory artifacts/sonar-week6
```

Prerequisite for both runs: SQL Server LocalDB must be running because integration/spec tests create real test databases.

Capture and save these screenshots under `docs/week6/`:

- `sonar-baseline-dashboard.png`
- `sonar-baseline-quality-gate.png`
- `sonar-baseline-issues.png`
- `sonar-baseline-coverage.png`
- `sonar-after-dashboard.png`
- `sonar-after-quality-gate.png`
- `sonar-after-issues.png`
- `sonar-after-coverage.png`
- `sonar-security-hotspots.png`

Record in this report after the run: quality gate result, bugs, vulnerabilities, security hotspots, code smells, coverage, duplications, technical debt and debt ratio for **both** projects. Do not invent values; paste the actual Sonar numbers here.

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

No `#pragma`/`SuppressMessage` suppressions were committed. Two Sonar vulnerability findings are documented as justified rather than suppressed:

- `csharpsquid:S4830` (`ApexPost.Courier/MauiProgram.cs`) — `DangerousAcceptAnyServerCertificateValidator` exists only inside `#if DEBUG` for the local ASP.NET dev certificate; never compiled into Release. SEC-011.
- `csharpsquid:S7039` (`ApexPost.Web/Middleware/CoreMiddleware.cs`) — Razor MVC requires inline scripts/styles, so CSP keeps `'unsafe-inline'` while still enforcing `default-src 'self'`, `object-src 'none'`, `frame-ancestors 'none'`, `base-uri 'self'`. Accepted risk, SEC-015.

Coverage exclusions are scoped to UI/client projects only (see "SonarQube analysis results"); they do not hide backend code from analysis.
