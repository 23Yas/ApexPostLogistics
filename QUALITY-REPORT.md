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

No Sonar suppressions have been committed yet. If Sonar reports issues in generated/vendor code (`wwwroot/lib`, migrations, generated clients), document the exact rule/resource and reason here rather than editing generated files.
