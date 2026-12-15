# Week 6 Evidence Index

Screenshots/exports live in this folder. Do not commit memory dumps, real secrets, `.env` files, or logs containing personal data.

| Evidence | File(s) | Status |
|---|---|---|
| Sonar before analysis | `Sonar_ScreenShot_Before.png` | Captured |
| Sonar after analysis | `Sonar_ScreenShot_After.png` | Captured (coverage 70.4%, gate OK) |
| Sonar quality gates | `Sonar_QualityGates1.png`, `Sonar_QualityGates2.png` | Captured |
| Coverage import | `artifacts/sonar-week6/opencover/*.opencover.xml` (local artifact) + numbers in `QUALITY-REPORT.md` | Captured |
| Security hotspots | `sonar-security-hotspots.png` | Pending — 0 hotspots raised; capture the empty Security Hotspots page if required |
| Burp proxy/history | `burp-proxy-history.png` | Captured |
| Burp auth tests | `burp-auth-tests.png` | Captured |
| Burp authz tests | `burp-authz-tests.png` | Captured |
| Burp injection tests | `burp-injection-tests.png` | Captured |
| Burp security headers | `burp-headers.png` | Captured |
| Debugger breakpoint/tracepoint | `vs-debugging.png` | Captured |
| Diagnostic Tools | `vs-diagnostic-tool.png` | Captured |
| Memory/dump analysis | `vs-memory-usage.png` | Captured |
| Serilog structured log | `observability-logs.png`, `observability-serilog-sample.txt` | Captured |
| Trace view | `observability-traces.png` | Captured |
| Metric view | `observability-traces.png` (metrics shown in same trace/console view) | Captured |
| Admin login | `admin-login-page.png` | Captured |
| Admin shipments list | `admin-shipments.png` | Captured |
| Admin shipment detail/scans | `admin-shipment-detail.png` | Captured |
| Admin products | `admin-products.png` | Captured |
| Admin error state | `admin-error-state.png` | Captured |

## Reproduce automated evidence

```powershell
dotnet build ApexPostLogistics.slnx
dotnet test ApexPostLogistics.slnx
dotnet list ApexPostLogistics.slnx package --vulnerable --include-transitive
.\scripts\analyze-sonar.ps1 -SonarToken $env:SONAR_TOKEN -ProjectKey apexpost-logistics-week6 -ProjectVersion week6 -ResultsDirectory artifacts/sonar-week6
```

Sonar/Burp/VS evidence was captured manually on localhost only.
