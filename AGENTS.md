# AGENTS.md

Guidance for coding agents (Claude Code, GitHub Copilot CLI and others) working in this repository.

## Project Overview

Fili.PlaySphere is a cross-platform Avalonia 12 multi-console emulator **frontend prototype** (MVVM
with CommunityToolkit.Mvvm) that also manages external game stores (Heroic-style:
Steam/Epic/GOG/Amazon). Except for the Game Boy core, emulation, downloading, store auth and cloud
sync are mocked behind service interfaces. `tst/Fili.PlaySphere.UnitTests` holds headless UI tests
that run the real `App` (xunit v3, Avalonia.Headless).

**The trail of work:** `docs/built.md` is what exists (area by area, with the code, the test or
live run that checks it, and since when), `docs/plan.md` what is left, and `docs/decisions.md` the
owner's decisions (D1…, in their own words, dated), open questions (Q1…) and choices made without
the owner (C1…). **Whenever you add, remove or change functionality, update built.md in the same
change**, and move a finished plan item there. A decision the owner makes in a session goes into
decisions.md in that session; a recommendation they have not confirmed is a question. A git
script's commit body names the decision, question or plan row it carries out.

Published identities stay dotless: `com.filiarrochada.filiplaysphere`, the `%AppData%\FiliPlaySphere`
app-data folder (moving it would orphan an install's config, saves and store sessions).

## Commands

```powershell
dotnet build Fili.PlaySphere.sln                               # all heads
dotnet test Fili.PlaySphere.sln                                # headless UI tests (tst/)
dotnet run --project src/Fili.PlaySphere.Desktop               # usual dev loop on Windows
dotnet run --project src/Fili.PlaySphere.Browser               # WASM; https://localhost:7169 / http://localhost:5235
dotnet build src/Fili.PlaySphere.Android                       # API 36 platform required; user-local SDK fallback wired in the csproj
dotnet build src/Fili.PlaySphere.iOS                           # compiles on Windows; deploying needs a Mac
dotnet run --project src/Fili.PlaySphere.Desktop -c Debug_DataTest   # throwaway data: isolated app-data folder, own bin/obj
```

Configurations `Debug`, `Release`, `Debug_DataTest` are declared once in `Directory.Build.props`,
which restates the SDK's debug defaults for `Debug_DataTest` (the SDK applies them only to a
configuration named exactly `Debug`) and defines `DATATEST`. **Anything keyed off
`Configuration == 'Debug'` in a csproj (e.g. the `AvaloniaUI.DiagnosticsSupport` asset conditions)
must accept `Debug_DataTest` too.**

Everything targets **net10.0** (the heads as `net10.0-browser`/`-android`/`-ios`). The shared
project and Desktop head were on net8.0 until adopting the `Fili.MudAvalonia.Theme` package,
which is net10.0 and cannot be referenced from net8.0.

## Architecture

One shared UI project plus thin bootstrap heads, and UI-free class libraries, all under `src/`:

- **Fili.PlaySphere.Domain** — observable domain models (Game, ConsolePlatform, GameCollection,
  Achievement, DownloadTask, SaveFile), still in the `Fili.PlaySphere.Models` namespace, plus
  `ILibraryContentSource` (`Fili.PlaySphere.Content`). References base Avalonia only (cover-art
  brushes). Placeholder cover art is generated (`CoverArt.Gradient` + initials) — **never add
  external/copyrighted imagery.**
- **Fili.PlaySphere.DemoContent** — `DemoContentSource`, the fictional sample universe. Test data:
  loaded **only in Debug_DataTest builds** (`AppConfig.IsDataTest`), where `config.json`'s
  `LoadDemoContent` can still switch it off; Debug/Release start empty and show real content only.
  Never reference it outside `AppServices`.
- **Fili.PlaySphere.Stores** — real store backends (Steam, Legendary/Epic, Nile/Amazon, GOG), OAuth
  in `Auth/`, `OfflineFolderScanner`. Two invariants: **local operations never reach a store
  account** (probing and `includeAccountLibrary: false` are offline-only, account contact at launch
  is opt-in), and **local games never require a store connection**. Details in `.claude/rules/stores.md`.
- **Fili.PlaySphere.Emulation** — `IEmulatorCore` abstractions every console core implements (frame
  stepping, 0xAARRGGBB framebuffer, `EmulatorButton`, battery-RAM persistence, save states). net10.0, **no
  Avalonia dependency — keep it that way.**
- **Fili.PlaySphere.Emulation.GameBoy** — DMG+CGB core (SM83 interpreter, MBC1/2/3/5, scanline PPU,
  hardware timer, joypad, HDMA, double speed, MBC3 clock, versioned save states). APU is a register
  stub. `GameBoyTestRomTests` runs the mooneye ROMs it passes (`tst/.../TestRoms/mooneye`, MIT):
  **vendor only a ROM the core passes, with its licence**, and never a ROM with no licence. A change to
  a state-carrying field must change `Save`/`Load` and bump `GameBoyMachine.StateVersion`. GBA is ARM
  hardware — a separate future core, never this one.
- **Fili.PlaySphere.Streaming** — the app's own client for a Sunshine game-streaming host: pairing,
  launch, RTSP, a managed ENet client and the encrypted control channel. UI-free. **Written only
  from Wolf's protocol docs and the Wolf (MIT) and Moonshine (BSD-2) sources: never open, read or
  translate Sunshine's, Moonlight's or moonlight-common-c's code (GPL)**, nor summaries of it; what
  they leave unknown is found by experiment against a real host.
  **The app ships no FFmpeg (D10):** `Decoding/` loads the person's own libavcodec through its own
  small binding (C24), so never add an FFmpeg package, bundle its libraries or look in another
  application's folder; tests that decode set `PLAYSPHERE_FFMPEG` to a folder or skip.
  `SunshineApps`/`SunshineGameSync` are the other direction: they list the library in the Sunshine
  on this machine, whose apps run the Desktop head's `--launch <store:id>` (`GameLauncher`). An app
  there is ours only by that command, so **changing its shape orphans every synced app.**
- **Fili.PlaySphere.Translations** — the UI's text, referencing nothing: `IMessages` is a partial
  interface split by area (`Interfaces/Messages/IMessages.<Area>.cs`), `ITranslations` adds the
  language's codes, and each language is one partial class (`Languages/English/English.<Area>.cs`)
  that the compiler holds to the whole contract; `LanguageCache` finds them by reflection.

All frontend features live in **Fili.PlaySphere**:

- **Services:** `AppServices` is the **manual composition root** (no DI container by design); view
  models take it by constructor. `LibraryService` starts empty unless given a content source;
  `DownloadService` simulates progress with a `DispatcherTimer`; `EmulationService` is the core
  registry (extension → core factory); `FilePickerService` wraps StorageProvider (the shell hands it
  its TopLevel in `MainView.OnLoaded`); `BatterySaveStore` persists .sav files next to `config.json`.
  `StoreService` owns the four canonical stores: it probes the real backends (`DetectBackendsAsync`,
  idempotent) and connect/sync import **real** entitlements when a backend exists (replacing that
  store's demo games; `StoreGame.IsReal` + `LaunchTarget`), else falls back to simulation. Real
  games launch through the backend; automated installs are not wired yet.
- **Library:** one list, Heroic-style — `LibraryViewModel.InstalledStoreGames` (installed/local
  entries from `StoreService.Games`) renders above the console games and rebuilds when that
  collection changes. `AppServices` starts `DetectBackendsAsync` so those games exist before the
  Stores screen is ever opened.
- **Player:** `AppCommands.OpenRom` → file picker → `PlayerViewModel`/`PlayerView` — DispatcherTimer
  frame loop, blits `VideoBuffer` into a Bgra8888 `WriteableBitmap` (row-by-row `Marshal.Copy`, no
  unsafe), keyboard map + on-screen pad in code-behind, `XYFocus` disabled inside the player so
  arrow keys reach the game. Pages get `OnDeactivated()` (pause + save battery on navigate-away).
- **Gamepad:** a head supplies an `IGamepadService` through `GamepadInput.Factory` before the app
  starts (Desktop: `SdlGamepadService`, SDL3 on its own thread, gamepad subsystem only, merged
  pads, left stick as D-pad); elsewhere it is `NullGamepadService`. `GamepadNavigator` (attached
  to the TopLevel in `MainViewModel.AttachTopLevel`) raises the matching key on the focused
  element with `KeyDeviceType.Gamepad`, so screens need no gamepad code of their own; a page
  wanting raw buttons calls `Capture` (the player does, in `OnActivated`), and Guide always stays
  Escape so a game can be left. Keep `Fili.PlaySphere` free of SDL: it is shared with the
  browser and mobile heads.
- **`Services/AppCommands.cs`:** static app-wide commands (`OpenGame`, `ToggleFavourite`,
  `PauseDownload`, …) bound in item DataTemplates via `{x:Static s:AppCommands.X}` to avoid
  ancestor-lookup bindings. Initialized in `App.OnFrameworkInitializationCompleted`; `AttachShell`
  wires section jumps once `MainViewModel` exists.
- **Navigation:** `NavigationService` holds a back stack of `PageViewModel`s. Top-level sections are
  cached singletons (state/filters survive switching); detail pages are pushed per navigation.
  `MainView`'s `ContentControl` + the reflection `ViewLocator` map VM → View by name, so **every
  `FooViewModel` needs a `FooView`** in the parallel `Views/` namespace.
- **Cover art:** `CoverArtView` is the only place artwork renders — generated gradient+initials
  underneath, `CoverImage` (real store art) over it when known. `CoverImageService` resolves
  `StoreGame.CoverImageUrl` off the UI thread, caches bytes in `<app-data>/covers`, fails soft to
  the placeholder. Sources: Steam CDN by appid, Epic `keyImages` from legendary metadata,
  `gog:<productId>` tokens resolved through **GogNet** (v2 `boxArtImage`, v1 tile logo fallback),
  and image files in an install folder (`LocalArtwork`). Downloads are anonymous and gated on
  `AppConfig.DownloadCoverArt`; never bundle imagery in the repo.
- **Theming:** the UI is MudBlazor, drawn by the `Fili.MudAvalonia.Theme` package: its classes
  for every look it has (type ramp `h1`–`h6`/`subtitle1-2`/`body1-2`/`caption`/`overline`,
  buttons, `icon` buttons, chips, cards, papers, avatars, badges, alerts, skeletons, progress,
  fields), its 4px radius, its control sizes and its font weights. **The app keeps no copy of a
  theme look** - no app type scale, button variant, icon size, radius token or blanket style
  on a theme-templated type - and owns only what MudBlazor has no component for (the dialog
  paper, the star rating, the clickable card, the on-screen pad, cover art) plus the colour:
  palettes swapped by `ThemeManager` override the theme's `Fili*` tokens (always
  `DynamicResource`; both palettes carry the same keys). **App styles never reach into the
  theme's template parts** (no `/template/ … #PART_…` outside a ControlTheme the app defines).
  See `.claude/rules/theming.md`.

## Conventions

- **No text a person reads is written in a view or in code.** A view binds
  `{loc:Localize Area_Thing}` (`xmlns:loc="using:Fili.PlaySphere.Services"`); a view model or
  service reads `AppServices.Localizer.Current.Area_Thing`, never `Localizer.Instance`. Add the key
  to the area's `IMessages` file and to every language's (`English`, `Portuguese`, which is
  European Portuguese: ecrã, ficheiro, transferir), in key order; text two areas share is `Common_`.
  Values go in as `{0}` with `string.Format` and a doc comment saying what each takes, never by
  joining translated pieces; counts get `_One`/`_Many`. Logic never compares translated text: an
  option list is a (value, label) pair. Text a page builds in code is reread in
  `OnLanguageChanged()`. Store, product and backend names, game titles and demo data are not
  translated. `LocalizationTests` fails on a literal in a view, a key the contract lacks, an empty
  string or placeholders that differ between languages.
- **GogNet** is the NuGet package `GogNet` (version in `Directory.Packages.props`). It wraps only
  GOG's **public, anonymous** endpoints — account OAuth stays in `Fili.PlaySphere.Stores/Auth`.
- Keep all Avalonia packages on the same version (in `Directory.Packages.props`).
- Compiled bindings are on: every view and DataTemplate needs `x:DataType`. `TextBox.Watermark` is
  obsolete in Avalonia 12 — use `PlaceholderText`.
- Dev-state previews: Settings → Developer switches `ILibraryService.DevState`
  (Loading/Empty/Error/Offline), rendered by the Library screen.
- All persisted state hangs off one folder name: `AppConfig.AppDataFolderName`, mirrored by
  `TokenStore.AppDataFolderName`. Under `DATATEST` both become `FiliPlaySphere.DataTest`, so
  Debug_DataTest cannot touch a normal install — **keep any new app-data path going through them.**
- Controls take the theme's (MudBlazor's) sizes - there is no app touch-target floor. Give
  icon-only buttons `AutomationProperties.Name` (and a tooltip), and never communicate state by
  colour alone (pair chips/text/shape).
- **Buttons lead with an icon** from `Styles/Icons.axaml`: a common action is an icon button, a
  labelled action a `start-icon` and its text, and any button holding an icon gets
  `AutomationProperties.Name` (a screen reader reads no name out of a panel). Text alone only
  where it is the choice itself (filter chips, stars, the pad, cards). `ButtonIconTests` holds both.

## Where the rest lives

- `.claude/rules/stores.md` — store backends, OAuth, offline folders, the two account invariants.
- `.claude/rules/theming.md` — palettes, using the theme's classes, what stays the app's own, style files.
- `.claude/rules/views.md` — responsive shell, sidebar, dialogs.
- `docs/built.md`, `docs/plan.md`, `docs/decisions.md` — the trail of work (above); `README.md`.
