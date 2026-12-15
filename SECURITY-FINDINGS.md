# Week 6 Security Findings

Scope: `ApexPost.Api`, `ApexPost.Web`, `ApexPost.Admin.Client`, `ApexPost.Courier*`, typed client, tests and configuration. Only the local application was tested.

## Automated scan results

| Tool | Command | Result |
|---|---|---|
| NuGet vulnerability audit | `dotnet list ApexPostLogistics.slnx package --vulnerable --include-transitive` | **0 vulnerable packages** after remediation |
| .NET analyzers | `Microsoft.CodeAnalysis.NetAnalyzers` added to API/Application/Infrastructure/Web/test projects | Build warnings only; no analyzer errors |
| Secret-pattern review | repository grep for connection strings, JWT keys, API keys, `Html.Raw`, `MarkupString`, `FromSqlRaw`, `ExecuteSqlRaw` | No committed production secrets; no unsafe raw-SQL or HTML rendering found |
| Unit/integration regression tests | `dotnet test ApexPostLogistics.slnx` | **211 passed, 0 failed** (151 unit + 48 integration + 12 BDD) |

## Findings table

| ID | Tool | Category | Location | Severity | Status | Fix / reasoning |
|---|---|---|---|---|---|---|
| SEC-001 | NuGet audit | Vulnerable dependencies | `ApexPost.Api`, `ApexPost.Infrastructure`, `ApexPost.Web`, Blazor clients | High | Fixed | Upgraded transitive packages to patched versions: `Microsoft.Bcl.Cryptography 10.0.16`, `System.Security.Cryptography.Pkcs 10.0.16`, `System.Security.Cryptography.Xml 10.0.16`, `System.Text.Json 11.0.1`, `Microsoft.Extensions.Validation 10.0.16`, Blazor packages `10.0.14`. Final scan reports no vulnerable packages. |
| SEC-002 | Manual/SAST review | SQL injection | `ApexPost.Infrastructure/ExtraAdapter.cs` | Medium | False positive / safe by design | `Database.SqlQuery` and `ExecuteSqlAsync` use EF Core `FormattableString` parameters (`{branch}`, `{day}`, `{threshold}`, etc.), not string concatenation. No `FromSqlRaw`/`ExecuteSqlRaw` usage found. |
| SEC-003 | Manual/SAST review | XSS | Razor/Blazor/API responses | Medium | Fixed / verified safe | Razor encodes output by default; no `Html.Raw` or `MarkupString` found. API returns `application/problem+json`; admin panel renders API `detail` as text. |
| SEC-004 | Manual/SAST review | Insecure storage | `ApexPost.Courier`, admin client | Medium | Fixed / verified safe | MAUI stores JWT only in `SecureStorage`. Admin WASM keeps JWT in memory only; no `localStorage`/`sessionStorage` token persistence. |
| SEC-005 | Manual/SAST review | Hardcoded secrets | `appsettings*.json`, tests, docs | High | Fixed / verified safe | Production config contains empty secrets. Demo passwords/JWT test key are fictional local-test values in tests/README only. Real values must come from User Secrets/environment variables. |
| SEC-006 | Security review | Missing browser hardening on API | `ApexPost.Api/Program.cs` | Medium | Fixed | Added `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, CSP for API (`default-src 'none'`) and documentation routes. Regression assertion added to `BlazorApiIntegrationTests`. |
| SEC-007 | Authorization review | Over-broad product write access | `ApexPost.Api/Controllers/ProductsController.cs` | High | Fixed | Product create/update/delete now require `Admin`; reads remain authenticated. Regression test `Products_Write_RequiresAdminRole` proves Courier gets 403. |
| SEC-008 | Logging review | Sensitive data exposure | `ApexPost.Api/Observability/*` | High | Fixed | Serilog masking policy/enricher masks passwords, tokens, API keys, emails, names, addresses and similar fields. Unit tests prove secrets do not reach sinks. |
| SEC-009 | Performance/security review | N+1 scan lookup | `ShipmentsV2Controller.GetShipments` | Medium | Fixed | Replaced per-shipment `GetLatestScanAsync` with batched `GetLatestScansAsync`; reduces DB load and log/trace noise. |
| SEC-010 | SonarQube `Web:S5725` | CDN subresource integrity | `ApexPost.Admin.Client/wwwroot/index.html` | Minor | Fixed | Added `integrity="sha384-QWTKZyjpPEjISv5WaRU9OFeRpok6YctnYmDr5pNlyT2bRjXh0JMhjY6hW+ALEwIH"` and `crossorigin="anonymous"` to the Bootstrap CSS link. |
| SEC-011 | SonarQube `csharpsquid:S4830` | TLS certificate validation | `ApexPost.Courier/MauiProgram.cs` | Critical | Justified (dev-only) | `DangerousAcceptAnyServerCertificateValidator` is inside `#if DEBUG` so the Android emulator/Desktop can trust the local ASP.NET dev certificate. It is never compiled into Release builds; production uses normal validation. |
| SEC-012 | SonarQube `xml:S5332` | Cleartext traffic | `ApexPost.Courier/Platforms/Android/AndroidManifest.xml` | Minor | Fixed | Set `android:usesCleartextTraffic="false"`. |
| SEC-013 | SonarQube `xml:S6358` | Application data backup | `ApexPost.Courier/Platforms/Android/AndroidManifest.xml` | Major | Fixed | Set `android:allowBackup="false"` so courier tokens/scan data are not included in Android backups. |
| SEC-014 | SonarQube `csharpsquid:S2245` | Weak random number generator | `ApexPost.Courier.Offline/FakeShipmentUploader.cs` | Major | Fixed | Replaced `new Random()` with `RandomNumberGenerator.GetInt32(0, 100)` for the simulated upload outcome. |
| SEC-015 | SonarQube `csharpsquid:S7039` | Permissive CSP | `ApexPost.Web/Middleware/CoreMiddleware.cs` | Major | Justified (accepted risk) | Razor MVC pages rely on inline scripts/styles, so `script-src`/`style-src` keep `'unsafe-inline'`. CSP still enforces `default-src 'self'`, `object-src 'none'`, `frame-ancestors 'none'`, `base-uri 'self'`. Hardening to nonces/external files is tracked as future work. |

Fix commits for traceability: SEC-001..009 in `0ae40dc`/`98f0486`/`94d7802`; SEC-010..015 in `cbe5fac`; coverage/tests in `02b14ab`; review fixes (S4830 pragma, TransactionService refactor) in `c393eab`. Key locations: `ApexPost.Api/Program.cs` (~L117 OTel resource, ~L307 middleware), `ApexPost.Courier/MauiProgram.cs` L63-76, `ApexPost.Courier/Platforms/Android/AndroidManifest.xml` L3, `ApexPost.Courier.Offline/FakeShipmentUploader.cs` L17, `ApexPost.Web/Middleware/CoreMiddleware.cs` L122, `ApexPost.Admin.Client/wwwroot/index.html` L10.

## Burp Suite dynamic testing

Burp Suite Community is GUI-driven; the user must perform proxy/repeater capture on localhost. The automated equivalents below are already covered by integration/unit tests and can be repeated manually in Burp.

| Test | Request | Expected | Automated evidence | Burp evidence to capture |
|---|---|---|---|---|
| Missing JWT | `GET /api/v2/shipments` without `Authorization` | 401 `application/problem+json` | Existing API auth tests | Proxy history + response |
| Tampered JWT | Valid JWT with modified signature/payload | 401 | JWT bearer validation | Repeater before/after |
| Expired JWT | Token with past `exp` | 401 | `ValidateLifetime=true`, admin client clears session | Repeater + admin login redirect |
| Wrong partner key | `GET /api/v2/partner/shipments/{tracking}` with bad `X-Api-Key` | 401/403 ProblemDetails | `ApiIntegrationTests` partner-key cases | Repeater |
| Courier IDOR | Upload scans with another `courierId` | 403 | `UploadScans` claim check | Repeater |
| Role escalation | Courier token calls shipment create/update/delete or product write | 403 | `[Authorize(Roles="Admin")]` + `Products_Write_RequiresAdminRole` | Repeater |
| SQLi payloads | `' OR '1'='1`, tracking/status/city filters | 400/404/empty result, no data leak | EF parameterization; no raw SQL | Repeater + Decoder |
| XSS payloads | `<script>alert(1)</script>` in shipment/product fields | Stored as text; rendered escaped | Razor default encoding; no `MarkupString` | Response + browser render |
| Security headers | Inspect API/Web responses | HSTS prod, CSP, XCTO, XFO, Referrer-Policy | New middleware + integration assertion; Web `SecurityHeadersMiddleware` | Proxy history |
| Cookie flags | Web login cookie | HttpOnly, SameSite=Lax, Secure on HTTPS | `ApexPost.Web/Program.cs` cookie config | Decoder/cookie jar |

### Manual Burp checklist

1. Start API: `dotnet run --project ApexPost.Api`.
2. Start admin: `dotnet run --project ApexPost.Admin.Client`.
3. Configure Burp proxy and browser to `127.0.0.1:8080`.
4. Run the table above; save screenshots to `docs/week6/burp-*.png`.
5. Record request/response pairs in `docs/week6/burp-evidence.md`.

## Secrets handling

- No real JWT key, DB connection string, partner API key or password is committed.
- Development JWT key is randomly generated per process when `Jwt:Key` is absent; production throws if missing.
- If any real secret was ever committed outside this workspace, rotate it; deleting the file is insufficient.
