# ApexPost Admin Panel

`ApexPost.Admin.Client` is a Blazor WebAssembly admin frontend for the ApexPost
REST API. It is frontend-only: all data access goes through `ApexPost.ApiClient`
(`ApexApiClient`) over HTTPS — there is no direct database access.

## Features

- **Staff login/logout** via `POST api/auth/login` (JWT bearer, 8-hour tokens).
- **Protected routes** — every page requires the `Admin` role; the login page is
  the only anonymous route.
- **Expired-token handling** — a 401 from any API call clears the session and
  returns to `/login?expired=1`; tokens whose `exp` claim has passed are treated
  as logged out before calls are made.
- **Shipments** — paged list with status/city filters (API `page`, `pageSize`,
  `status`, `city` query params), create, edit, delete, detail view and a
  read-only scan-history table.
- **Products** — full CRUD against `api/products` with dropdowns for the
  category/tax enums.
- **ProblemDetails UX** — 400/401/403/404/409 responses surface the API's
  `detail` text via `ApiErrorText` (bad request, session expired, access denied,
  not found, conflict).

## Run locally

1. Start the API (SQL Server LocalDB + user secrets configured — see README):

   ```
   dotnet run --project ApexPost.Api
   ```

   The API listens on `https://localhost:7145` (and `http://localhost:5254`).

2. Start the admin client:

   ```
   dotnet run --project ApexPost.Admin.Client
   ```

   The panel listens on `https://localhost:7194` (and `http://localhost:5226`).
   `wwwroot/appsettings.json` points `ApiBaseUrl` at `https://localhost:7145/`;
   change it if the API runs elsewhere.

3. Sign in with an Administrator account, e.g. the seeded demo admin
   `ella.north@apexpost.local` / `ApexPostAdmin123!` (fictional, local only).
   Non-admin staff accounts can authenticate but are denied access to the panel.

## CORS

The API's `Cors:AllowedOrigins` (in `ApexPost.Api/appsettings.Development.json`)
must include the admin client's origin. The development defaults already include
`http://localhost:5226` and `https://localhost:7194`. For other environments add
the deployed origin to `Cors:AllowedOrigins` configuration — never `*`.

## Notes

- The JWT is kept in memory only (WASM has no secure storage); refreshing the
  page requires signing in again.
- Shipment delete is only permitted by the API while status is `Created`;
  attempting it later returns 409 and the panel shows the API's message.
- Bootstrap 5 is loaded from a CDN in `wwwroot/index.html`; there are no
  Blazor component-library dependencies.
