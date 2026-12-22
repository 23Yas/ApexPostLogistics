# ApexPost Branch App — MAUI design notes (Weeks 7–8)

## Project structure
Single MAUI project `ApexPost.Branch` targeting `net10.0-android` and `net10.0-windows10.0.19041.0`, added to `ApexPostLogistics.slnx`. It references only `ApexPost.Client` (the Week 4 NSwag typed client). Shared `Resources/` (icon, splash, fonts, `Styles/Colors.xaml`, `Styles/Styles.xaml`); platform code under `Platforms/Android` and `Platforms/Windows`.

## Handlers
A MAUI control is inflated from XAML into a cross-platform control; its **handler** (e.g. `EntryHandler`, `ButtonHandler`) maps it to the native view — Android `EditText`/`Button`, WinUI `TextBox`/`Button`. Two customisations in `HandlerCustomizations.cs` via the handler mapper:
- Android `EntryHandler.Mapper.AppendToMapping("ApexPostFlatEntry")` removes the underline (`BackgroundTintList` transparent) and increases touch padding.
- Windows `ButtonHandler.Mapper.AppendToMapping("ApexPostStyledButton")` sets `CornerRadius=8`, `MinHeight=44`, `Padding` on the native WinUI button.

## XAML decisions
- **XAML compilation**: `MauiXamlInflator=SourceGen` in the csproj compiles XAML to C# at build time, giving compile-time validation, faster startup and smaller binaries vs runtime inflation. This is the .NET MAUI source generator (SourceGen), which is distinct from the older XamlC compiled-bindings path; there is no `[XamlCompilation]` attribute because SourceGen is the default and only inflater in .NET 10.
- **Resources/styles**: `Colors.xaml` holds brand/status colours plus light/dark pairs; `Styles.xaml` has implicit styles (Label, Entry, Picker, Button, Page) and explicit styles (`HeadingLabel`, `SectionLabel` `BasedOn` `HeadingLabel`, `CardFrame`, `PrimaryButton`, `GhostButton`, `DangerButton`). Theme switching uses `{AppThemeBinding}` in setters and `{DynamicResource ...Brush}` resources, switched at runtime via `Application.Current.UserAppTheme` in Settings.
- **Markup extensions**: `{Binding}` with `StringFormat` (e.g. `{}{0:0.##} kg`, `£{0:0.00}`), `{StaticResource}`, `{DynamicResource}`, `{AppThemeBinding}`, `{OnIdiom}` (e.g. `SectionLabel` font size adapts Phone/Tablet/Desktop in `Styles.xaml`), `{OnPlatform}` (e.g. Settings heading `FontSize="{OnPlatform Android=20, Default=24}"` — the Windows/macOS keys are rejected by the WinUI XamlCompiler pass, so `Default` carries the desktop value), `{x:Static services:ApiBaseAddress.Current}` (Settings API address), and custom markup extensions written: `StatusColorExtension`, `HasTextExtension`, `TabBackgroundExtension`, `TabForegroundExtension`, `InverseBoolExtension` (`Converters/Converters.cs`, `IMarkupExtension` + `IValueConverter`).

## Layouts per screen
- Sign-in: `VerticalStackLayout` form inside `ScrollView`; `Grid`-free centred column.
- Dashboard: `ScrollView` page; stat cards in a `Grid` — 2×2 on phone, single row of 4 on wide windows via `VisualStateManager` `AdaptiveTrigger` (`MinWindowWidth=700`) toggling two named grids; `FlexLayout Wrap` quick actions.
- Shipments: `Entry` search, `FlexLayout Wrap` status chips, `AbsoluteLayout` containing the `CollectionView` (`LayoutBounds 0,0,1,1 All`) plus a floating "+ New" `Button` (`PositionProportional` bottom-right) — the classic FAB use; paging `HorizontalStackLayout`.
- Details: `Grid` rows; Overview tab `ScrollView` with label/value `Grid` (140,* columns); Scan history `CollectionView`; header `HorizontalStackLayout` tab toggle swaps two `ContentView`s (`IsVisible` bound) — Stage-2 style content switching.
- Form: `ScrollView` + `Grid` (weight/price side-by-side), `Entry`/`Picker`, per-field error labels.
- Settings: `ScrollView` cards; theme `Switch`; sign-out `DangerButton`.
- Adaptivity: `{OnIdiom}` font sizing in styles, `{OnPlatform}` font size on the Settings heading, `VisualStateManager`/`AdaptiveTrigger` for the dashboard stat grid, platform differences via handler customisations and the `ApiBaseAddress` platform partials (`https://localhost:7145/` on Windows, `http://10.0.2.2:5254/` on the Android emulator — cleartext permitted via `android:usesCleartextTraffic` in `AndroidManifest.xml`).

## MVVM
```
View (XAML + minimal code-behind)          e.g. ShipmentsPage
        │  {Binding} / {Binding Command}
        ▼
ViewModel (ObservableObject)               e.g. ShipmentsViewModel
        │  IShipmentDataService calls (async, IsBusy, errors → messages)
        ▼
IShipmentDataService                       ApiShipmentDataService / InMemoryShipmentDataService
        │  typed client calls only (no raw HTTP in VMs)
        ▼
ApexPost.Client (Week 4 NSwag typed client + Client.Auth.cs partial)
        │  HTTP + Bearer JWT (in-memory SessionService)
        ▼
ApexPost.Api  /api/auth/login, /api/v2/shipments, .../scans
```
`ObservableObject` (`SetProperty` + `[CallerMemberName]`), own `RelayCommand`/`AsyncRelayCommand` (`ICommand`, `CanExecute`, `CanExecuteChanged`, re-entrancy guard = no double-submit). One VM per screen; `ObservableCollection` for lists; `IsBusy` on every async command; API errors mapped to friendly messages; 400 `errors` dictionary shown beside matching fields. View → VM → `IShipmentDataService` → `ApexPost.Client` typed client → API. Services are created once in `App` and injected through VM constructors (no DI container). Only VMs call the service.

## Navigation map
- Sign-in is the window root (`CreateWindow`); on `SessionService.SessionChanged` the root swaps to `AppShell` (never wrapped in `NavigationPage`).
- `AppShell` flyout: header (avatar/name/role from the JWT session) + `FlyoutItem` routes `dashboard`, `shipments`, `new-shipment`, `settings`.
- Flyout switches use `Shell.Current.GoToAsync("//route")`; the custom `BottomNavBar` (`ContentView` with `ActiveRoute` and `NavigationCommand` BindableProperties) floats on Dashboard/Shipments/Settings. Its buttons bind `Command`/`CommandParameter` to the page ViewModel's `NavigateCommand`, which calls `ShellNavigator.GoToTabAsync` — navigation lives in the ViewModel, not the control's code-behind; the control only highlights the active route.
- Details and edit pages are pushed with `Navigation.PushAsync`, passing the tracking number / `ShipmentDetails` through the page constructor. After save the form returns via `PopAsync` (edit, pushed page) or `GoToAsync("//shipments")` (create, a flyout page with nothing to pop); the list reloads `OnAppearing`.

## Screen → API endpoints
| Screen | Calls |
|---|---|
| Sign-in | `POST /api/auth/login` (added as `Client.LoginAsync` partial; JWT kept in memory) |
| Dashboard | `GET /api/v2/shipments` (+`status=` filters; totals computed client-side — no summary endpoint exists) |
| Shipments list | `GET /api/v2/shipments?page=&pageSize=&status=&city=` |
| Details | `GET /api/v2/shipments/{tn}` + `GET .../scans` |
| Create | `POST /api/v2/shipments` |
| Edit | `PUT /api/v2/shipments/{tn}` + `PATCH .../status` when status changed |
| Delete | `DELETE /api/v2/shipments/{tn}` (confirm dialog) |
| Settings | none (theme + sign-out clear the in-memory token) |

## Error handling
`ApiShipmentDataService` maps `ApiException`/network failures to `ApiServiceException`: 400→field errors, 401→session cleared + "Session expired" + return to sign-in, 403→permission message, 404→not found, 409→ProblemDetails detail, 429→too many attempts, network→"Can't reach the server".

## API limitations recorded (no back-end changes made)
- Sign-in is `POST /api/auth/login` (email+password), not `/api/v2/auth/token`; the typed client had no auth method so `Client.Auth.cs` adds `LoginAsync` + bearer attachment inside `ApexPost.Client`.
- No summary endpoint and no total count → dashboard totals and "page X of Y" are approximations from page-1 data.
- No free-text search parameter → the search box filters the loaded page client-side.
- `PATCH .../status` and scan upload require the `Courier` role, which `/api/auth/login` cannot issue (only `/dev/token` in Development) → status changes from the app will return 403 for staff accounts; handled as "You don't have permission".
- Create/Edit/Delete require `Admin`; seeded admins: `ella.north@apexpost.local` / `ApexPostAdmin123!`, `theo.martin@apexpost.local` / `ApexPostAdministrator123!`.
- Seed shipments use `APX########` (no dash) and legacy statuses, so v2 detail routes (`APX-\d{8}`) may 404 on old rows; shipments created by the app use the correct format.
- No 429 rate limiting exists in the API; the handler is implemented but cannot be triggered live.
- The shipment API has no branch/depot field, so the create/edit form has no branch `Picker` (the brief lists "status, branch" as an example); only the status `Picker` is bound to a real API field.
- This API's 400 ProblemDetails carries only `title`/`detail` — no per-field `errors` dictionary — so `ApplyError` first maps any `errors` entries it finds, then falls back to keyword-matching the detail text ("tracking", "weight", "price", "phone", "name", "address", "city", "status") onto the matching field.

## AI usage note
Built with Devin (Cognition) and Claude (Anthropic). AI generated the MAUI project scaffold integration, all Views/ViewModels/services/controls, handler customisations, docs; the human supplied the assignment brief and verified requirements. All code was written and reviewed in this repo; API contract details were read from the actual controllers/DTOs.

## Platform note — Android emulator
The Android emulator is not available/working on this development device, so Android screenshots could not be captured. The app builds cleanly for `net10.0-android` and uses `http://10.0.2.2:5254/` as its base address (documented above); all Android-specific code paths (handler customisation, platform base address) compile for the Android target. Windows screenshots in `docs/week7-8/` were captured against the live API.
