# Week 9 — Design decisions (D1–D8)

> Fill in the measurement tables with YOUR numbers from YOUR device, attach a
> screenshot per decision, then sign the handwritten summary and photograph it
> through the intake camera. Delete this note before submitting.

## D1 — Barcode library

**Options considered:** `ZXing.Net.Maui.Controls` vs `BarcodeScanning.Native.Maui` + `QRCoder`.

| Measure | ZXing | Other library |
|---|---|---|
| Decode time, same label, 3 tries | _?_ s | _?_ s (or "not tried because…") |
| Reads label on screen | _yes/no_ | _yes/no_ |
| Reads label on paper | _yes/no_ | _yes/no_ |
| Windows support | _yes/no_ | _yes/no_ |

**Choice:** ZXing.Net.Maui.Controls 0.10.4 — one package covers scanning
(`CameraBarcodeReaderView`) AND label generation (`BarcodeGeneratorView` QR +
Code 128), so no second barcode library was needed.
**Trade-off:** _e.g. heavier camera pipeline than a native scanner_.
**Would change with more time:** _e.g. try BarcodeScanning.Native for decode speed_.
**Evidence:** `docs/week9/d1-*.png`

## D2 — Photo quality vs size

| Measure | Value |
|---|---|
| File size, full-size photo | _?_ MB |
| File size, chosen size/compression | _?_ MB |
| Storage location | `AppDataDirectory/intake-photos/*.jpg` (copied out of the picker cache) |
| When old photos are deleted | _your policy — e.g. never / on intake delete_ |

**Choice:** _what you implemented/observed_.
**Trade-off:** _…_
**Would change:** _…_
**Evidence:** `docs/week9/d2-*.png`

## D3 — GPS accuracy vs speed

| Measure | Medium | High |
|---|---|---|
| Time to fix, try 1/2/3 (indoors) | _?_ | _?_ |
| Reported accuracy (m) | _?_ | _?_ |
| Time to fix, try 1/2/3 (outdoors) | _?_ | _?_ |
| Reported accuracy (m) | _?_ | _?_ |

**Choice:** `GeolocationAccuracy.Medium`, 15 s timeout (`IntakeViewModel`,
`BranchFinderViewModel`). Last-known location: _yes/no_.
**Trade-off:** _…_
**Would change:** _…_
**Evidence:** `docs/week9/d3-*.png`

## D4 — Permission timing and denial

| Permission | When asked | Refuse once shows | Refuse permanently shows |
|---|---|---|---|
| Camera | _first scan / first photo_ | _…_ | _… + Open settings_ |
| Location | _first GPS action / branch finder_ | _…_ | _… + Open settings_ |

**Choice:** requested at point of use via `Permissions.RequestAsync`; denied →
status message + Open settings (`PermissionHelper`, `AppInfo.ShowSettingsUI`).
**Trade-off:** _…_
**Would change:** _…_
**Evidence:** `docs/week9/d4-*.png`

## D5 — CSV import on errors

| Question | Your answer |
|---|---|
| Continue or stop on first invalid row? | _continue — invalid rows are skipped, valid rows still import_ |
| Duplicate / 409 handling | _per-row result "Duplicate (409)" shown in preview_ |
| Maximum rows | _200 (`CsvImportViewModel.MaxRows`)_ |
| Test result with `samples/shipments.csv` | _…_ |

**Choice:** continue-on-error, per-row API results, 200-row cap.
**Trade-off:** _…_
**Would change:** _…_
**Evidence:** `docs/week9/d5-*.png`

## D6 — Pass the object or pass an ID

| Navigation | What is passed | Why |
|---|---|---|
| bag → bag-summary | `DispatchBag` **object** via `ShellNavigationQueryParameters` | in-memory batch state; reloading from API impossible — the bag isn't persisted server-side |
| list → details/edit/label/intake | `trackingNumber` **string** | cheap, serialisable, lets the target reload fresh data from the API (single source of truth) |

**Trade-off:** _…_
**Would change:** _…_
**Evidence:** `docs/week9/d6-*.png` (optional — code refs fine)

## D7 — Dispatch bag rules

| Rule | Value |
|---|---|
| Default limit | _20 (`DispatchBagViewModel.DefaultBagLimit`), editable in Settings_ |
| At the limit | _bag marked full, further scans rejected with message_ |
| Unknown tracking numbers | _rejected — checked against the API (404)_ |
| Duplicate shown | _rejected with "Duplicate rejected: …" + vibration_ |

**Choice:** strict reject for both duplicates and unknowns.
**Trade-off:** _…_
**Would change:** _…_
**Evidence:** `docs/week9/d7-*.png`

## D8 — Windows fallback

| Feature | Windows behaviour | Why |
|---|---|---|
| Scanner (UC1) | manual-entry panel, "not available on this device" | ZXing camera preview is Android/iOS only |
| Intake photo (UC2) | file picker still works; GPS shows unavailable | no viewfinder, but capture isn't camera-dependent |
| GPS (UC2/UC6) | "not available" message; branches list unsorted | no reliable location on desktop test rigs |
| Label/barcode (UC4) | fully works | `BarcodeGeneratorView` is managed drawing, no camera |

**Choice:** degrade, never crash — every device feature has a fallback path.
**Trade-off:** _…_
**Would change:** _…_
**Evidence:** `docs/week9/d8-*.png`
