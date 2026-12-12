# Mobile / Courier Security Review

Scope: `ApexPost.Courier` (.NET MAUI), `ApexPost.Courier.Offline`, `ApexPost.Courier.Offline.Console`, and API auth used by the courier app.

## Token storage

- JWT is stored with MAUI `SecureStorage` under `auth_token` (`Pages/LoginPage.xaml.cs`).
- `AuthHeaderHandler` reads it per request and attaches `Authorization: Bearer ...`.
- No JWT, password or API key is written to `Preferences`, a plain file, or the offline database.

## Transport security

- API uses HTTPS (`https://localhost:7145` in development).
- Dev certificate bypass code is guarded by `#if DEBUG`; Release builds keep normal TLS validation.
- Production must use a trusted certificate; never disable validation outside DEBUG.

## Authorization boundary

- Scan upload requires `Courier` role and a `courierId` claim.
- Controller rejects scans whose `CourierId` differs from the token claim (403), preventing courier-IDOR uploads.
- Partner tracking endpoint uses `X-Api-Key`; keys are configuration/User-Secrets only, never committed.

## Offline storage

- `ApexPost.Courier.Offline` stores pending scans locally for sync.
- Review note: scan notes/location are operational data; do not store customer PII or credentials in offline notes.
- Sync is idempotent by client-generated scan IDs; duplicates are skipped by the API.

## Logging

- API Serilog masking applies to API-side logs.
- MAUI client should avoid logging tokens/passwords; current review found token handling in `SecureStorage`/`AuthHeaderHandler` only.

## Required manual evidence

Capture device/simulator screenshots for:

- Login screen before/after auth.
- Pending scans/offline sync screen.
- Secure storage usage explanation in debugger/inspector if available.
- Release vs Debug certificate behavior note.
