# Burp Evidence Worksheet

Only test `localhost` / `127.0.0.1`. Never point Burp at external sites.

| ID | Area | Request | Expected | Actual | Result | Screenshot |
|---|---|---|---|---|---|---|
| B-01 | Auth | `GET /api/v2/shipments` without `Authorization` | 401 ProblemDetails |  |  | `burp-auth-missing-jwt.png` |
| B-02 | Auth | Same request with tampered JWT signature | 401 ProblemDetails |  |  | `burp-auth-tampered-jwt.png` |
| B-03 | Auth | Same request with expired JWT | 401; admin returns to `/login?expired=1` |  |  | `burp-auth-expired-jwt.png` |
| B-04 | AuthZ | Courier token calls `POST /api/v2/shipments` | 403 ProblemDetails |  |  | `burp-authz-role-escalation.png` |
| B-05 | AuthZ | Courier uploads scan with another `courierId` | 403 ProblemDetails |  |  | `burp-idor-courier-id.png` |
| B-06 | AuthZ | Courier calls product `POST/PUT/DELETE /api/products` | 403 ProblemDetails |  |  | `burp-authz-products.png` |
| B-07 | Injection | SQLi payload in `status`, `city`, tracking number, JSON body | 400/404/empty; no data leak |  |  | `burp-sqli.png` |
| B-08 | Injection | XSS payload in shipment/product fields | Stored as text; rendered escaped |  |  | `burp-xss.png` |
| B-09 | Headers | Inspect API response headers | CSP, XCTO, XFO, Referrer-Policy; HSTS in non-Dev |  |  | `burp-headers-api.png` |
| B-10 | Headers | Inspect Web login response/cookie | CSP, XCTO, XFO; cookie HttpOnly/SameSite/Secure |  |  | `burp-headers-web.png` |

For each vulnerable result: record the fix commit, retest request/response, and save the retest screenshot beside the original.
