# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Fili.PlaySphere is a cross-platform Avalonia 12 multi-console emulator **frontend prototype** (MVVM with CommunityToolkit.Mvvm) that also manages external game stores (Heroic-style: Steam/Epic/GOG/Amazon). Except for the Game Boy core, emulation, downloading, store auth and cloud sync are mocked behind service interfaces. There is no test project.

**MANDATORY: `FUNCTIONALITY.md` at the repo root is the functionality registry. Whenever you add, remove or change any functionality, update that file in the same change — no exceptions.**

## Commands

```powershell
# Build the whole solution (desktop, browser, Android, iOS heads)
dotnet build Fili.PlaySphere.sln

# Run on desktop (the usual dev loop on Windows)
dotnet run --project Fili.PlaySphere.Desktop

# Run in the browser (WebAssembly; serves on https://localhost:7169 / http://localhost:5235)
dotnet run --project Fili.PlaySphere.Browser

# Android (API 36 platform required; a user-local SDK fallback is wired in the csproj)
dotnet build Fili.PlaySphere.Android
# iOS compiles on Windows; deploying requires a Mac
dotnet build Fili.PlaySphere.iOS

# Debug against throwaway data (isolated app-data folder, own bin/obj)
dotnet run --project Fili.PlaySphere.Desktop -c Debug_DataTest
```

Configurations: `Debug`, `Release`, `Debug_DataTest` — declared once in `Directory.Build.props`, which also restates the SDK's debug defaults for `Debug_DataTest` (the SDK only applies them to a configuration named exactly `Debug`) and defines `DATATEST` there. Anything that keys off `Configuration == 'Debug'` in a csproj (e.g. the `AvaloniaUI.DiagnosticsSupport` asset conditions) must accept `Debug_DataTest` too.

TFM note: the shared project and Desktop head target net8.0; the Browser/Android/iOS heads target **net10.0-**\* because Avalonia 12 platform packages (Avalonia.Browser/.Android/.iOS 12.x) only ship net10 assemblies.

## Architecture

One shared UI project plus thin bootstrap heads, and UI-free class libraries:

- **Fili.PlaySphere.Domain/** — the observable domain models (Game, ConsolePlatform, GameCollection, Achievement, DownloadTask, SaveFile), still in the `Fili.PlaySphere.Models` namespace, plus `ILibraryContentSource` (`Fili.PlaySphere.Content`). References base Avalonia only (cover-art brushes). Placeholder cover art is generated (`CoverArt.Gradient` + initials) — never add external/copyrighted imagery.
- **Fili.PlaySphere.DemoContent/** — `DemoContentSource`, the entire fictional sample universe. It is test data: loaded **only in Debug_DataTest builds** (`AppConfig.IsDataTest`), where `config.json`’s `LoadDemoContent` can still switch it off; Debug/Release never load it, so they start empty and show real content only. Never reference it outside `AppServices`.
- **Fili.PlaySphere.Stores/** — real store backends behind `IStoreBackend` (probe/list/launch): `SteamBackend` (local client via own VDF parser + steam:// launch), `LegendaryBackend`/`NileBackend` (read those CLIs' config dirs; launch via CLI), `GogBackend` (goggame-*.info scan + direct exe launch). All fail-soft; constructor overrides pin roots/config dirs for testing — an override must never fall back to machine-wide paths.
  - `Auth/` — real OAuth: `IStoreAuthenticator` + `GogAuthenticator`/`EpicAuthenticator` implement the authorization-code flow via the system browser with the user pasting the code back (no WebView in Avalonia), using the same public client credentials/endpoints as gogdl/legendary. **These live calls are unverified against real servers** — keep that caveat in any docs you touch. `TokenStore` persists sessions as plain JSON in app-data (migrating to the OS credential store is open work).
  - `OfflineFolderScanner` — imports games from arbitrary folders: goggame manifest first, else heuristic exe pick (excludes uninstallers/installers/redists, prefers name-matching then shallow+large). Backends implementing `ISupportsOfflineFolders`/`ISupportsSignIn` (GOG, Epic) are wired to `AppConfig.{Gog,Epic}OfflineFolders` and launch offline games by exe path.
  - **Local operations must never reach a store account.** `IStoreBackend.ProbeAsync` is offline-only (no token refresh, no HTTP) and `GetGamesAsync(includeAccountLibrary: false)` must not use a stored session. `StoreService.RefreshStoreAsync(store, includeAccountLibrary: false)` — used by folder add/remove/rescan — also leaves `ConnectionState`/`AccountName`/`IsSignedIn` untouched. Contacting an account at launch is gated on `AppConfig.AutoSyncStoresOnLaunch` (default **off**).
  - **Local games must never require a store connection.** `StoreGame.IsLocal` (folder import or local install) makes a game visible in `RebuildVisibleGames` regardless of `ConnectionState`; `RefreshStoreAsync` runs for every available backend at startup and only marks OAuth-capable stores `Connected` when a session exists (otherwise `HasLocalGames` + "Local games only"). Sign-out/disconnect drop account-derived entries but keep `IsOffline` ones.
- **Fili.PlaySphere.Emulation/** — `IEmulatorCore` abstractions all console cores implement (frame stepping, 0xAARRGGBB framebuffer, `EmulatorButton`, battery-RAM persistence). net8.0, no Avalonia dependency — keep it that way.
- **Fili.PlaySphere.Emulation.GameBoy/** — DMG+CGB core (SM83 interpreter, MBC1/2/3/5, scanline PPU, timer, joypad, HDMA, double speed). APU is a register stub; not yet validated against Blargg/mooneye test ROMs. GBA is ARM hardware — separate future core, never this one.

All frontend features live in **Fili.PlaySphere/**:

- `Services/` — interfaces + implementations. `AppServices` is the **manual composition root** (no DI container by design); view models take it by constructor. `LibraryService` starts empty unless given a content source; `DownloadService` simulates progress with a `DispatcherTimer`. `EmulationService` is the core registry (extension → core factory); `FilePickerService` wraps StorageProvider (the shell hands it its TopLevel in `MainView.OnLoaded`); `BatterySaveStore` persists .sav files next to `config.json`. `StoreService` owns the four canonical store integrations (steam/epic/gog/amazon): it probes the real backends (`DetectBackendsAsync`, idempotent), and connect/sync import **real** entitlements when a backend is available (replacing that store's demo games; `StoreGame.IsReal` + `LaunchTarget`), falling back to simulation otherwise. Launch of real games goes through the backend; automated installs are not wired yet.
- Player: `AppCommands.OpenRom` → file picker → `PlayerViewModel`/`PlayerView` — DispatcherTimer frame loop, blits `VideoBuffer` into a Bgra8888 `WriteableBitmap` (row-by-row `Marshal.Copy`, no unsafe), keyboard map + on-screen pad in code-behind, `XYFocus` disabled inside the player so arrow keys reach the game. Pages get `OnDeactivated()` (used to pause + save battery on navigate-away).
- `Services/AppCommands.cs` — static app-wide commands (`OpenGame`, `ToggleFavourite`, `PauseDownload`, …) bound in item DataTemplates via `{x:Static s:AppCommands.X}` to avoid ancestor-lookup bindings. Initialized in `App.OnFrameworkInitializationCompleted`; `AttachShell` wires section jumps after `MainViewModel` exists.
- Navigation: `NavigationService` holds a back stack of `PageViewModel`s. Top-level sections are cached singletons (state/filters survive switching); detail pages (`GameDetailsViewModel`, etc.) are pushed per navigation. `MainView`'s `ContentControl` + the reflection `ViewLocator` map VM → View by name, so every `FooViewModel` needs a `FooView` in the parallel `Views/` namespace.
- Dialogs: overlay-based (works on mobile/browser, no native windows). `DialogService.ShowAsync` pushes a `DialogViewModel<TResult>`; the shell renders `TopDialog` over a scrim. Escape/scrim-tap dismissal handled in `MainView` code-behind.
- Cover art: `CoverArtView` is the only place artwork renders — generated gradient+initials underneath, with `CoverImage` (real store art) drawn over it when known. `CoverImageService` resolves `StoreGame.CoverImageUrl` off the UI thread, caches bytes in `<app-data>/covers`, and fails soft to the placeholder. Art sources: Steam CDN by appid, Epic `keyImages` from legendary metadata, `gog:<productId>` tokens resolved through the **GogNet** SDK (v2 `boxArtImage`, v1 tile logo as fallback), and image files found in an install folder (`LocalArtwork`). **Backends must stay offline in `GetGamesAsync(includeAccountLibrary: false)`** — that is why GOG emits a token instead of calling the API itself. Downloads are anonymous and gated on `AppConfig.DownloadCoverArt`; never bundle imagery in the repo.
- The library is one list, Heroic-style: `LibraryViewModel.InstalledStoreGames` (installed/local entries from `StoreService.Games`) renders above the console games and rebuilds when that collection changes. `AppServices` starts `DetectBackendsAsync` so those games exist before the Stores screen is ever opened.
- Theming: palettes are ResourceDictionaries with identical keys (`Styles/Palette.Dark.axaml`, `Palette.HighContrast.axaml`) swapped at runtime by `ThemeManager`; **always consume themed brushes with DynamicResource**. All animations live in `Styles/Motion.axaml`, detached wholesale when reduced-motion is on. Icons are hand-drawn `StreamGeometry` resources in `Styles/Icons.axaml` (even-odd fill; no icon package).
- Responsive shell: `MainView.axaml.cs` sets `compact` (<720), `medium` (<1160), `wide` classes from width; XAML styles switch sidebar/rail/bottom-nav. Two gotchas those styles depend on: selectors must be `:is(UserControl).compact …` (a bare `UserControl` type selector does not match the derived `MainView`), and `Border#Sidebar` must get its width from a style — a local `Width=` on the element beats every style. Screens use `WrapPanel` grids and horizontal scroll rows rather than fixed layouts.
- Sidebar: grouped Heroic-style navigation built in `MainView.axaml` from `MainViewModel`'s `LibraryNavItems` / `StoresNavItem` / `StoreLinks` / `ManageNavItems` (all reusing the `NavItems` instances, so selection and badges stay in sync with the rail and bottom nav). Rows come from the shared `SidebarNavItem` / `SidebarStoreItem` templates and invoke `AppCommands` so the same template works inside an `ItemsControl` and a bare `ContentControl`. The footer holds About/Quit/version plus a manual collapse toggle (`IsSidebarCollapsed`, previewable with `PFS_COLLAPSE_SIDEBAR=1`). The store submenu folds under a chevron (`IsStoreListExpanded`), and the community/support rows after the last separator open `AppLinks` URLs through `TopLevel.Launcher` — those constants are placeholders pointing at the reference project (Heroic) until Fili.PlaySphere has pages of its own.
- Shared item templates (game card/row, console card, achievement card) live in `Styles/CardTemplates.axaml`, merged app-wide; screen-specific templates stay in their view's resources.

## Conventions

- **External dependency: `GogNet`** (the `Gog.NET/` repo, a sibling of this one under the same workspace folder, following `guidelines/refit-api-client-sdk.md`). Referenced from `Fili.PlaySphere.csproj` by the relative path `..\..\..\Gog.NET\src\GogNet\GogNet.csproj`, so that sibling repo has to be checked out next to this one to build; swap it for a `PackageReference` once GogNet is on NuGet. It only wraps GOG's **public, anonymous** endpoints — account OAuth stays in `Fili.PlaySphere.Stores/Auth`.
- Package versions are centrally managed in `Directory.Packages.props` — keep all Avalonia packages on the same version.
- Compiled bindings are on by default: every view and DataTemplate needs `x:DataType`. `TextBox.Watermark` is obsolete in Avalonia 12 — use `PlaceholderText`.
- Dev-state previews: Settings → Developer switches `ILibraryService.DevState` (Loading/Empty/Error/Offline), rendered by the Library screen.
- All persisted state hangs off one folder name: `AppConfig.AppDataFolderName`, mirrored (deliberately duplicated, since `Fili.PlaySphere.Stores` must not reference the UI project) by `TokenStore.AppDataFolderName`. Under `DATATEST` both become `FiliPlaySphere.DataTest`, so the Debug_DataTest configuration cannot touch a normal install's config.json, saves or store sessions — keep any new app-data path going through them.
- Keep interactive elements ≥40px, give icon-only buttons `AutomationProperties.Name`, and never communicate state by colour alone (pair badges/text/shape).
