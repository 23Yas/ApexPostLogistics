# Week 9 — Branch Operations Toolkit: design notes

Extends the Weeks 7–8 app into the branch team's daily tool: seven use cases
(UC1–UC7) plus a Toolkit MVVM migration, URI Shell routes, compiled bindings
and a full Light/Dark/System theme system. The live ApexPost API remains the
source of truth; the typed client (`ApexPost.Client`) is the only network path.

## Route table (Part B)

| Route | Page | Parameters | Who navigates there |
|---|---|---|---|
| `dashboard`, `shipments`, `new-shipment`, `settings` | flyout `ShellContent` items (unchanged) | `new-shipment?trackingNumber=` prefill | flyout + bottom bar |
| `shipment-details` | `ShipmentDetailsPage` | `trackingNumber` (query) | Shipments list, scanner result |
| `shipment-edit` | `ShipmentFormPage` | `trackingNumber` (query → loads shipment) | details page Edit |
| `scanner` | `ScannerPage` | `purpose=find\|intake\|bag` | bottom-bar Scan, dispatch bag |
| `intake` | `IntakePage` | `trackingNumber` (query) | details page "Receive at counter" |
| `dispatch-bag` | `DispatchBagPage` | returns `scanResult` from scanner | shipments flyout entry |
| `bag-summary` | `BagSummaryPage` | `Bag` complex object | bag page "Close bag" |
| `label` | `LabelPage` | `trackingNumber` (query) | details page "Label" |
| `csv-import` | `CsvImportPage` | — | shipments flyout entry |
| `branch-finder` | `BranchFinderPage` | — | flyout entry |
| `day-report` | `DayReportPage` | — | flyout entry |

All routes registered with `Routing.RegisterRoute` in `AppShell`.
Constructor passing is gone: `ShipmentDetailsPage(trackingNumber)` and
`ShipmentFormPage(existing)` became parameterless routed pages that implement
`IQueryAttributable` and forward the query dictionary to their ViewModels.

### Navigation forms used

- **Simple query**: `shipment-details?trackingNumber=APX-12345678`,
  `scanner?purpose=find`, `new-shipment?trackingNumber=…` (prefill).
- **Complex object**: `DispatchBagViewModel.CloseBagAsync` calls
  `GoToAsync("bag-summary", new ShellNavigationQueryParameters { ["Bag"] = _bag })`
  — the bag (items, start/end times, duplicates rejected, limit) crosses
  ViewModel → ViewModel with no page involvement.
- **Return result**: the shared scanner returns
  `GoToAsync("..", new Dictionary<string,object> { ["scanResult"]=…, ["found"]=… })`.
  `DispatchBagPage`/`DashboardPage` receive it via `IQueryAttributable`.
- **Relative routes**: `..` (pop, also used after delete/save-intake) and
  `//shipments` absolute where a flyout page has nothing to pop.

## Toolkit migration (Part C)

Every ViewModel now derives from `CommunityToolkit.Mvvm.ComponentModel.ObservableObject`
with `[ObservableProperty]` fields and `[RelayCommand]` methods; the hand-written
`Mvvm/ObservableObject.cs` and `Mvvm/Commands.cs` were deleted (still in Git
history).

Before → after (ShipmentsViewModel paging):

```csharp
// before
NextPageCommand = new AsyncRelayCommand(NextPageAsync, () => _hasMore);
((AsyncRelayCommand)NextPageCommand).RaiseCanExecuteChanged();

// after
[RelayCommand(CanExecute = nameof(CanNextPage))]
private async Task NextPageAsync() => await LoadPageAsync(_page + 1);
private bool CanNextPage() => _hasMore;
// finally { NextPageCommand.NotifyCanExecuteChanged(); }
```

Also used: `CanExecute` + `NotifyCanExecuteChanged` (sign-in, save, paging),
`AllowConcurrentExecutions` default-off for async commands, `CancellationTokenSource`
+ `Cancel` command for the CSV import loop, `[NotifyPropertyChangedFor]`-style
manual `OnPropertyChanged` for computed props (`IsScans`, `CountText`).

- **Behaviors**: `toolkit:EventToCommandBehavior` (`Appearing` → `RefreshCommand`
  on Dashboard). Custom: `TrackingNumberBehavior` (upper-case, `APX-`+8 digits,
  red tint while invalid) on the shipment form and `NumericRangeBehavior`
  (min/max + numeric keyboard, red tint out of range) on weight/price.
- **Converters**: own `IValueConverter`s — `StatusColor`, `HasText`,
  `TabBackground/Foreground`, `InverseBool`, `PathToImageSource` (photo →
  `ImageSource` with placeholder), plus the Week 9 additions
  `CoordinatesExtension` (`"lat,lng"` → `"18.5204° N, 73.8567° E"`, used on the
  day report), `DistanceExtension` (metres → `"850 m"`/`"2.4 km"`, used on the
  branch finder) and `CsvRowStateExtension` (row → green/red border on the CSV
  preview). CommunityToolkit.Maui converters used: `InvertedBoolConverter` and
  `IsStringNotNullOrEmptyConverter` (Intake page) and `BoolToObjectConverter`
  (dispatch-bag full-state colour).
- **Command attributes**: `[RelayCommand(CanExecute=…, AllowConcurrentExecutions=false)]`
  on the CSV import; `[NotifyCanExecuteChangedFor]` on `ValidRows`/`InvalidRows`/
  `IsImporting` and `[NotifyPropertyChangedFor]` on `ValidRows`/`InvalidRows`
  for the group headers.
- **Scan feedback**: `FlashFeedback` in the scanner — colour flash on the status
  bar + `Vibration.Default.Vibrate` (60 ms accept / 120 ms reject); duplicate
  rejection in the bag also vibrates. `VIBRATE` declared in the Android manifest.
- **FileSaver**: `CommunityToolkit.Maui.Storage.FileSaver` for UC7 CSV export.
- **Handler customisation (new this week)**: `PickerHandler` mapping
  `ApexPostFlatPicker` on Android removes the spinner underline tint and adds
  touch padding (intake condition + settings theme pickers).

## Advanced binding (Part A)

`x:DataType` on every `ContentPage` and every `DataTemplate` (including the
`sys:String` status-chip template and `models:` item templates);
`<WarningsAsErrors>XC0022;XC0025</WarningsAsErrors>` in the csproj. Two-way
bindings on all form fields, Settings theme picker, intake form and CSV rows.
`StringFormat` used for weight, dates/times, coordinates and "n of m imported".

## Use cases, permissions and Windows fallbacks (Part D)

| UC | Flow | Permission | Windows fallback |
|---|---|---|---|
| UC1 scan→find | bottom-bar Scan → `scanner?purpose=find` → ZXing `CameraBarcodeReaderView` (+torch, manual entry) → details route or `new-shipment` prefill | camera (ZXing handles prompt) | `IsSupported=false`: manual-entry panel only, no crash |
| UC2 intake | details → `intake?trackingNumber=` → `MediaPicker.CapturePhotoAsync` (copied to `AppDataDirectory/intake-photos`), condition picker, notes, GPS via `Geolocation` 15 s timeout → `IntakeStore` JSON + best-effort `UploadScansV2Async` | `Permissions.Camera`, `Permissions.LocationWhenInUse`; denied → message + Open Settings | camera picker still works via file picker; GPS shows "not available" |
| UC3 dispatch bag | `dispatch-bag` → scan (camera or typed) → duplicate reject, API 404 reject, live `n of limit` count → `bag-summary` with `DispatchBag` object | camera via scanner page | manual entry only |
| UC4 label | `label?trackingNumber=` → `BarcodeGeneratorView` QR (`QrCode`) + Code 128 (`Code128`) + city/weight | none | works fully (image generation is managed) |
| UC5 CSV import | `csv-import` → `FilePicker` (.csv filters per platform) → client-side validation → grouped preview → sequential `CreateShipmentAsync` with progress + Cancel; per-row 400/409 results | none | works fully |
| UC6 branch finder | `Resources/Raw/branches.json` (10 branches) + `Geolocation` → `Location.CalculateDistance` sort, distance via converter | `Permissions.LocationWhenInUse`; denied → unsorted list | "not available" message + unsorted list |
| UC7 day report | today's `IntakeStore` records, summary by condition/photo count → CSV via `FileSaver` | none | works fully |

Denied-permission UX: `PermissionHelper.DeniedMessage` + `AppInfo.ShowSettingsUI()`
("Open settings" path in each feature's status text).

## Theme system (Part E)

`Resources/Styles/Colors.xaml` = static palette (brand, status, light/dark pairs);
`LightTheme.xaml`/`DarkTheme.xaml` = theme brushes (`PageBackground`,
`CardBackgroundBrush`, …) swapped at runtime by `App.ApplyTheme`.
`App.ThemeMode` persisted via `Preferences`; Settings offers System/Light/Dark
(`Picker`, two-way bound). `UserAppTheme` follows device in System mode.
`StaticResource` for fixed values, `DynamicResource` for theme brushes.

## API gaps (recorded, not worked around)

- **No intake endpoint**: photos/condition/GPS stay on-device (`intake.json`);
  only a best-effort scan upload is attempted (`AddIntakeScanAsync` returns
  false on 403 rather than failing the intake).
- **No free-text search / total count**: shipments page filters the loaded
  page client-side; pagination unchanged.
- **Scan upload is role-limited**: CounterClerk tokens may 403 on
  `UploadScansV2Async` — intake still saves locally.
- **Cleartext**: `android:usesCleartextTraffic="true"` is development-only
  (emulator → `http://10.0.2.2:5254`); remove for release.
