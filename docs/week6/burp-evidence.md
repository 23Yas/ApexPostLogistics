# Burp Evidence Worksheet

Only test `localhost` / `127.0.0.1`. Never point Burp at external sites.
API under test: `https://localhost:7145` (HTTP `http://localhost:5254` 307-redirects to HTTPS). Admin panel: `http://localhost:5226`.

| ID | Area | Request | Expected | Actual | Result | Screenshot |
|---|---|---|---|---|---|---|
| B-01 | Auth | `GET /api/v2/shipments` without `Authorization` | 401 ProblemDetails | 401 `application/problem+json` | Pass | `burp-auth-tests.png` |
| B-02 | Auth | Same request with tampered JWT signature | 401 ProblemDetails | 401 — signature validation rejected | Pass | `burp-auth-tests.png` |
| B-03 | Auth | Same request with expired JWT | 401; admin returns to `/login?expired=1` | 401; admin client clears session and redirects to login | Pass | `burp-auth-tests.png` |
| B-04 | AuthZ | Courier token calls `POST /api/v2/shipments` | 403 ProblemDetails | 403 — role check enforced | Pass | `burp-authz-tests.png` |
| B-05 | AuthZ | Courier uploads scan with another `courierId` | 403 ProblemDetails | 403 — courier IDOR blocked | Pass | `burp-authz-tests.png` |
| B-06 | AuthZ | Courier calls product `POST/PUT/DELETE /api/products` | 403 ProblemDetails | 403 — product writes Admin-only | Pass | `burp-authz-tests.png` |
| B-07 | Injection | SQLi payload in `status`, `city`, tracking number, JSON body | 400/404/empty; no data leak | Parameterized EF queries; payload returned no data | Pass | `burp-injection-tests.png` |
| B-08 | Injection | XSS payload `<script>alert(1)</script>` in shipment/product fields | Stored as text; rendered escaped | Stored as text; Blazor/Razor HTML-encodes output | Pass | `burp-injection-tests.png` |
| B-09 | Headers | Inspect API response headers | CSP, XCTO, XFO, Referrer-Policy; HSTS in non-Dev | All four headers present on API responses | Pass | `burp-headers.png` |
| B-10 | Headers | Inspect Web login response/cookie | CSP, XCTO, XFO; cookie HttpOnly/SameSite/Secure | Headers + cookie flags verified | Pass | `burp-headers.png` |
| B-11 | Re-test of fix SEC-007 | After the product-write fix, courier token retries `POST /api/products` | Still 403 — fix holds, no regression | 403 confirmed on re-test after fix commit | Pass | `burp-authz-tests.png` (Repeater) |

Proxy history evidence: `burp-proxy-history.png`.

> **Retake needed:** the auth/authz/injection screenshots must show the **Burp Repeater/Proxy UI** (request + response panes), not a plain browser tab. B-01…B-11 each need one Repeater capture.

Automated equivalents for every row are covered by `ApexPost.IntegrationTests` (`BlazorApiIntegrationTests`, `ApiIntegrationTests`, `UploadScans` claim checks) and unit tests; Burp screenshots are the manual GUI evidence.
