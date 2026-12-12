# Week 6 Evidence Index

Place screenshots/exports here. Do not commit memory dumps, real secrets, `.env` files, or logs containing personal data.

| Evidence | Required file(s) | Status |
|---|---|---|
| Sonar baseline dashboard | `sonar-baseline-dashboard.png` | Pending manual Sonar run |
| Sonar baseline quality gate | `sonar-baseline-quality-gate.png` | Pending manual Sonar run |
| Sonar after dashboard | `sonar-after-dashboard.png` | Pending manual Sonar run |
| Sonar after quality gate | `sonar-after-quality-gate.png` | Pending manual Sonar run |
| Coverage import | `sonar-coverage.png`, `coverage.opencover.xml` path noted in QUALITY-REPORT | Script ready |
| Burp proxy/history | `burp-proxy-history.png`, `burp-auth-tests.png`, `burp-authz-tests.png`, `burp-injection-tests.png`, `burp-headers.png` | Pending Burp run |
| Debugger sessions | `debugging-breakpoint.png`, `debugging-diagnostics.png`, `debugging-dump-analysis.png` | Pending VS/dump run |
| Serilog structured log | `observability-serilog-sample.png`, `observability-serilog-sample.txt` | Masked sample committed; live screenshot pending |
| Trace view | `observability-trace.png` | Pending OTel/App Insights viewer |
| Metric view | `observability-metric.png` | Pending OTel/App Insights viewer |
| Admin panel screens | `admin-login.png`, `admin-shipments.png`, `admin-shipment-detail.png`, `admin-products.png`, `admin-error-403.png` | Pending UI capture |

## Reproduce automated evidence

```powershell
dotnet build ApexPostLogistics.slnx
dotnet test ApexPostLogistics.slnx
dotnet list ApexPostLogistics.slnx package --vulnerable --include-transitive
```

Sonar/Burp/VS evidence must be captured manually on localhost only.
