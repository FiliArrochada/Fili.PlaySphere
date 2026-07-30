# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

PlayFiliSphere is a cross-platform Avalonia 12 multi-console emulator **frontend prototype** (MVVM with CommunityToolkit.Mvvm) that also manages external game stores (Heroic-style: Steam/Epic/GOG/Amazon). Except for the Game Boy core, emulation, downloading, store auth and cloud sync are mocked behind service interfaces. There is no test project.

**MANDATORY: `FUNCTIONALITY.md` at the repo root is the functionality registry. Whenever you add, remove or change any functionality, update that file in the same change — no exceptions.**

## Commands

```powershell
# Build the whole solution (desktop, browser, Android, iOS heads)
dotnet build PlayFiliSphere.sln

# Run on desktop (the usual dev loop on Windows)
dotnet run --project PlayFiliSphere.Desktop

# Run in the browser (WebAssembly; serves on https://localhost:7169 / http://localhost:5235)
dotnet run --project PlayFiliSphere.Browser

# Android (API 36 platform required; a user-local SDK fallback is wired in the csproj)
dotnet build PlayFiliSphere.Android
# iOS compiles on Windows; deploying requires a Mac
dotnet build PlayFiliSphere.iOS
```

TFM note: the shared project and Desktop head target net8.0; the Browser/Android/iOS heads target **net10.0-**\* because Avalonia 12 platform packages (Avalonia.Browser/.Android/.iOS 12.x) only ship net10 assemblies.

## Architecture

One shared UI project plus thin bootstrap heads, and UI-free class libraries:

- **PlayFiliSphere.Domain/** — the observable domain models (Game, ConsolePlatform, GameCollection, Achievement, DownloadTask, SaveFile), still in the `PlayFiliSphere.Models` namespace, plus `ILibraryContentSource` (`PlayFiliSphere.Content`). References base Avalonia only (cover-art brushes). Placeholder cover art is generated (`CoverArt.Gradient` + initials) — never add external/copyrighted imagery.
- **PlayFiliSphere.DemoContent/** — `DemoContentSource`, the entire fictional sample universe. Loaded only when `config.json` (`AppConfig`, per-user app-data dir) has `LoadDemoContent: true` (default). Never reference it outside `AppServices`.
- **PlayFiliSphere.Stores/** — real store backends behind `IStoreBackend` (probe/list/launch): `SteamBackend` (local client via own VDF parser + steam:// launch), `LegendaryBackend`/`NileBackend` (read those CLIs' config dirs; launch via CLI), `GogBackend` (goggame-*.info scan + direct exe launch). All fail-soft; constructor overrides pin roots/config dirs for testing — an override must never fall back to machine-wide paths.
  - `Auth/` — real OAuth: `IStoreAuthenticator` + `GogAuthenticator`/`EpicAuthenticator` implement the authorization-code flow via the system browser with the user pasting the code back (no WebView in Avalonia), using the same public client credentials/endpoints as gogdl/legendary. **These live calls are unverified against real servers** — keep that caveat in any docs you touch. `TokenStore` persists sessions as plain JSON in app-data (migrating to the OS credential store is open work).
  - `OfflineFolderScanner` — imports games from arbitrary folders: goggame manifest first, else heuristic exe pick (excludes uninstallers/installers/redists, prefers name-matching then shallow+large). Backends implementing `ISupportsOfflineFolders`/`ISupportsSignIn` (GOG, Epic) are wired to `AppConfig.{Gog,Epic}OfflineFolders` and launch offline games by exe path.
  - **Local operations must never reach a store account.** `IStoreBackend.ProbeAsync` is offline-only (no token refresh, no HTTP) and `GetGamesAsync(includeAccountLibrary: false)` must not use a stored session. `StoreService.RefreshStoreAsync(store, includeAccountLibrary: false)` — used by folder add/remove/rescan — also leaves `ConnectionState`/`AccountName`/`IsSignedIn` untouched. Contacting an account at launch is gated on `AppConfig.AutoSyncStoresOnLaunch` (default **off**).
  - **Local games must never require a store connection.** `StoreGame.IsLocal` (folder import or local install) makes a game visible in `RebuildVisibleGames` regardless of `ConnectionState`; `RefreshStoreAsync` runs for every available backend at startup and only marks OAuth-capable stores `Connected` when a session exists (otherwise `HasLocalGames` + "Local games only"). Sign-out/disconnect drop account-derived entries but keep `IsOffline` ones.
- **PlayFiliSphere.Emulation/** — `IEmulatorCore` abstractions all console cores implement (frame stepping, 0xAARRGGBB framebuffer, `EmulatorButton`, battery-RAM persistence). net8.0, no Avalonia dependency — keep it that way.
- **PlayFiliSphere.Emulation.GameBoy/** — DMG+CGB core (SM83 interpreter, MBC1/2/3/5, scanline PPU, timer, joypad, HDMA, double speed). APU is a register stub; not yet validated against Blargg/mooneye test ROMs. GBA is ARM hardware — separate future core, never this one.

All frontend features live in **PlayFiliSphere/**:

- `Services/` — interfaces + implementations. `AppServices` is the **manual composition root** (no DI container by design); view models take it by constructor. `LibraryService` starts empty unless given a content source; `DownloadService` simulates progress with a `DispatcherTimer`. `EmulationService` is the core registry (extension → core factory); `FilePickerService` wraps StorageProvider (the shell hands it its TopLevel in `MainView.OnLoaded`); `BatterySaveStore` persists .sav files next to `config.json`. `StoreService` owns the four canonical store integrations (steam/epic/gog/amazon): it probes the real backends (`DetectBackendsAsync`, idempotent), and connect/sync import **real** entitlements when a backend is available (replacing that store's demo games; `StoreGame.IsReal` + `LaunchTarget`), falling back to simulation otherwise. Launch of real games goes through the backend; automated installs are not wired yet.
- Player: `AppCommands.OpenRom` → file picker → `PlayerViewModel`/`PlayerView` — DispatcherTimer frame loop, blits `VideoBuffer` into a Bgra8888 `WriteableBitmap` (row-by-row `Marshal.Copy`, no unsafe), keyboard map + on-screen pad in code-behind, `XYFocus` disabled inside the player so arrow keys reach the game. Pages get `OnDeactivated()` (used to pause + save battery on navigate-away).
- `Services/AppCommands.cs` — static app-wide commands (`OpenGame`, `ToggleFavourite`, `PauseDownload`, …) bound in item DataTemplates via `{x:Static s:AppCommands.X}` to avoid ancestor-lookup bindings. Initialized in `App.OnFrameworkInitializationCompleted`; `AttachShell` wires section jumps after `MainViewModel` exists.
- Navigation: `NavigationService` holds a back stack of `PageViewModel`s. Top-level sections are cached singletons (state/filters survive switching); detail pages (`GameDetailsViewModel`, etc.) are pushed per navigation. `MainView`'s `ContentControl` + the reflection `ViewLocator` map VM → View by name, so every `FooViewModel` needs a `FooView` in the parallel `Views/` namespace.
- Dialogs: overlay-based (works on mobile/browser, no native windows). `DialogService.ShowAsync` pushes a `DialogViewModel<TResult>`; the shell renders `TopDialog` over a scrim. Escape/scrim-tap dismissal handled in `MainView` code-behind.
- Theming: palettes are ResourceDictionaries with identical keys (`Styles/Palette.Dark.axaml`, `Palette.HighContrast.axaml`) swapped at runtime by `ThemeManager`; **always consume themed brushes with DynamicResource**. All animations live in `Styles/Motion.axaml`, detached wholesale when reduced-motion is on. Icons are hand-drawn `StreamGeometry` resources in `Styles/Icons.axaml` (even-odd fill; no icon package).
- Responsive shell: `MainView.axaml.cs` sets `compact` (<720), `medium` (<1160), `wide` classes from width; XAML styles switch sidebar/rail/bottom-nav. Screens use `WrapPanel` grids and horizontal scroll rows rather than fixed layouts.
- Shared item templates (game card/row, console card, achievement card) live in `Styles/CardTemplates.axaml`, merged app-wide; screen-specific templates stay in their view's resources.

## Conventions

- Package versions are centrally managed in `Directory.Packages.props` — keep all Avalonia packages on the same version.
- Compiled bindings are on by default: every view and DataTemplate needs `x:DataType`. `TextBox.Watermark` is obsolete in Avalonia 12 — use `PlaceholderText`.
- Dev-state previews: Settings → Developer switches `ILibraryService.DevState` (Loading/Empty/Error/Offline), rendered by the Library screen.
- Keep interactive elements ≥40px, give icon-only buttons `AutomationProperties.Name`, and never communicate state by colour alone (pair badges/text/shape).
