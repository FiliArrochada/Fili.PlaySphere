# Fili.PlaySphere

A cross-platform, retro-arcade-inspired **multi-console emulator frontend prototype** built with [Avalonia UI 12](https://avaloniaui.net/). Browse, organise, download and launch games from a fictional universe of consoles — arcade cabinets to disc-based machines — in one unified interface.

> **Prototype notice:** this is a prototype with real parts. The Game Boy / Game Boy Color core plays ROMs, and the Steam, Epic, GOG and Amazon backends import and launch installed games; other consoles, downloads, installs and cloud sync are simulated behind service interfaces so real implementations can be plugged in later. The demo universe's games, consoles and artwork are original and fictional.

## Features

- **One library, like Heroic** — installed games from every store (Steam, Epic, GOG, Amazon, folder imports) listed alongside the console catalogue, each card showing real store artwork fetched from public store CDNs/metadata and cached locally, with generated placeholder art as the fallback
- **Heroic-style grouped sidebar** — account block, LIBRARY / STORES / MANAGE groups with one row per storefront folding under the Stores group, Documentation / Community / Report a problem / Support / Quit after the last separator, and a version line plus manual collapse-to-mini-drawer toggle
- **Responsive shell** — drawer on wide displays, a mini drawer of icons on medium, bottom navigation with a "More" sheet on phones; adapts live to any window size (including browser resizing)
- **11 screens** — Home dashboard, Library (grid/list, search, filters, sorting), global Search, Game details, Console browser & details, Collections & collection details, Downloads, Saves, Achievements & per-game achievements, Settings
- **Simulated download manager** — live progress, speeds, ETAs, queue promotion, pause/resume/cancel/retry, Wi-Fi-only placeholder
- **Collections** — built-in and user-created, with create/rename/delete, cover mosaics and an add-games picker
- **Saves** — manual/auto/save-state entries, cloud-sync placeholders, conflict and syncing states, details dialog
- **Achievements** — overall completion, rarity, hidden achievements, progress achievements, per-console/per-game breakdowns
- **Theming** — arcade dark and high-contrast palettes swappable at runtime; reduced-motion preference detaches all animations
- **Input** — mouse, touch, keyboard and controller-style directional (XY) focus navigation; `Ctrl+K` opens search, `Esc` closes overlays / navigates back
- **State handling** — loading skeletons, empty, no-results, error and offline states, previewable from **Settings → Developer**

## Getting started

Prerequisites: [.NET SDK](https://dotnet.microsoft.com/download) 10 (every project targets net10.0), plus the `wasm-tools` / `android` / `ios` workloads for the browser and mobile heads.

```powershell
# Build everything
dotnet build Fili.PlaySphere.sln

# Desktop (Windows, macOS, Linux) — the usual dev loop
dotnet run --project src/Fili.PlaySphere.Desktop

# Browser (WebAssembly) — serves on https://localhost:7169
dotnet run --project src/Fili.PlaySphere.Browser

# Android (requires the API 36 platform; see note below)
dotnet build src/Fili.PlaySphere.Android

# iOS (compiles anywhere; deploying requires a Mac)
dotnet build src/Fili.PlaySphere.iOS
```

### Build configurations

Besides `Debug` and `Release` there is **`Debug_DataTest`** — the same debugging experience as `Debug`, but every bit of persisted state lives in a separate app-data folder, so you can throw test data at the app without disturbing your normal install:

```powershell
dotnet run --project src/Fili.PlaySphere.Desktop -c Debug_DataTest
```

| | `Debug` / `Release` | `Debug_DataTest` |
|---|---|---|
| App-data folder | `%AppData%\FiliPlaySphere` | `%AppData%\FiliPlaySphere.DataTest` |
| Contents affected | config.json, battery saves, store sessions | same, isolated (safe to delete wholesale) |
| Demo universe (Fili.PlaySphere.DemoContent) | never loaded | loaded (22 games, 6 consoles, mock downloads) |
| Window title | `FiliPlaySphere` | `FiliPlaySphere — Data Test` |
| Build output | `bin\Debug` / `bin\Release` | `bin\Debug_DataTest` |

The demo universe is part of what makes this a *data* test: only this configuration loads it, so `Debug` and `Release` show real content only. Because the folder starts out empty, a data-test run begins from stock defaults (demo content on, store auto-sync off) and any toggles you flip there stay there. Isolation is compile-time (`DATATEST`, set in `Directory.Build.props`), so it cannot leak into a Debug or Release build. The browser head has no persistent filesystem, so there is nothing to isolate there.

**Android SDK note:** .NET 10 Android targets API 36. If your Android SDK lacks it, install it with:

```powershell
dotnet build src/Fili.PlaySphere.Android -t:InstallAndroidDependencies -f net10.0-android `
  "-p:AndroidSdkDirectory=$env:LOCALAPPDATA\Android\Sdk" -p:AcceptAndroidSDKLicenses=true
```

The Android project automatically prefers `%LOCALAPPDATA%\Android\Sdk` when the API 36 platform is present there.

## Emulation cores

Real emulation is arriving core by core, starting with the Game Boy family:

- **Fili.PlaySphere.Emulation** — core abstractions every console core implements (`IEmulatorCore`: frame stepping, 0xAARRGGBB framebuffer, buttons, battery-RAM persistence)
- **Fili.PlaySphere.Emulation.GameBoy** — Game Boy / Game Boy Color (DMG + CGB) core: full SM83 interpreter, MBC1/2/3/5 mappers, scanline PPU with CGB palettes/VRAM banks, timer, joypad, OAM DMA + CGB HDMA, double-speed mode, the MBC3 real-time clock and save states. Audio is register-stubbed (no synthesis yet). It passes Blargg's `cpu_instrs` and `instr_timing` and 59 of the 103 mooneye acceptance and emulator-only ROMs; the rest need timing inside an instruction ([docs/built.md](docs/built.md)). Game Boy Advance is different (ARM) hardware and will be a separate core.

**Playing:** hit **Play a ROM…** on Home (or in the Consoles empty state) and pick a `.gb`/`.gbc` file. The player screen runs the core at ~59.7 fps with pixel-perfect scaling, keyboard controls (arrows, `Z` = B, `X` = A, `Enter` = Start, `Space` = Select, `P` = pause, `R` = reset), gamepad controls on desktop (D-pad or left stick, the right face button = A, the bottom one = B, Start, Back = Select, Guide to leave the game) and an on-screen touch pad for mobile. Battery-backed cartridge saves persist to the app-data folder automatically.

## Store management

Heroic-style store integration — plus Steam. The **Stores** section manages four canonical integrations, each mapped to the backend that will drive it for real later:

| Store | Backend |
|---|---|
| Steam | `steam-client` |
| Epic Games Store | `legendary` |
| GOG.com (DRM-free) | `gogdl` |
| Amazon Games | `nile` |

**Real backends are wired in** (`Fili.PlaySphere.Stores`). When a backend is detected on your machine, connecting a store imports your actual games:

- **Steam** — reads the local client's `libraryfolders.vdf` / `appmanifest_*.acf` / `loginusers.vdf` (installed games, sizes, last played, account) and launches via `steam://rungameid/…`
- **Epic** — reads legendary's config (account, owned + installed games) and launches via `legendary launch`; sign in once with `legendary auth`
- **GOG** — scans local `goggame-*.info` manifests (GOG Galaxy / gogdl folders, plus `GOG_GAMES_PATH`) and launches the DRM-free executables directly
- **Amazon** — reads nile's config (library + installs) and launches via `nile launch`; sign in once with `nile auth --login`

**Sign in to GOG and Epic (real OAuth).** "Sign in to GOG/Epic" opens the store's own login page in your browser; you paste back the authorization code the store hands you, and the app exchanges it for tokens (persisted and refreshed automatically). Your password is only ever entered on the store's website. This is the same authorization-code approach the `legendary` and `gogdl` CLIs use, since Avalonia has no embedded browser.

The **Epic flow is verified working** end-to-end (sign-in plus a real 513-game library fetch). The **GOG flow has not yet been exercised against live servers** — it follows gogdl's documented endpoints, so expect possible iteration on first use. On Windows the tokens are encrypted with DPAPI for the current user; on macOS and Linux they are still plain JSON in the app-data folder until the Keychain and libsecret are wired.

**Offline folder import — no store connection required.** GOG and Epic can import games straight from disk: "Add folder…" on the store's card or details page. Each subfolder is imported using its `goggame-*.info` manifest when present, otherwise the game executable is auto-detected (uninstallers, installers and redistributables ignored). Signing in is **never** required for this:

- Local installs and configured folders are **imported automatically at startup** — no button to press
- Such stores show "**Local games only**" and are honestly *not* marked as connected
- The games **launch their executable directly** — no store client, no CLI, no internet
- They **survive sign-out and "Remove library"**; remove the folder to drop them
- "Rescan" is available any time, connected or not

Signing in is purely additive: it appends the rest of your account's library on top of what's already on disk.

**Nothing contacts a store account unless you ask.** Folder imports and rescans are strictly local — no network, no use of a stored session, no change to your sign-in state. Even at launch, a signed-in account's library is only fetched if you enable *Settings → Stores → "Contact store accounts on launch"* (off by default); otherwise press "Refresh library" when you want it.

Stores without any of the above fall back to the simulated flow with fictional demo entitlements. Each store card shows its backend status (real vs simulated). Automated installs through the backends, Steam's online library (needs a Web API key) and Amazon in-app sign-in remain outstanding.

What exists, real or simulated and how each part is checked, is in **[docs/built.md](docs/built.md)**; what is left is in [docs/plan.md](docs/plan.md), and the reasons in [docs/decisions.md](docs/decisions.md).

## Demo content

The fictional sample universe (22 games, 6 consoles, collections, achievements…) lives in its own content pack, **Fili.PlaySphere.DemoContent**, behind the `ILibraryContentSource` interface. It is **test data, and only a `Debug_DataTest` build loads it** — `Debug` and `Release` start with an empty library and show real content only: stores you connect, folders you import, ROMs you open.

Inside a data-test build the `LoadDemoContent` flag in that build’s own `config.json` still applies (default `true`) and can be flipped in **Settings → Developer → Demo content** (takes effect on restart). That toggle is hidden in `Debug`/`Release`, where flipping it would do nothing.

## Project structure

```
src/
Fili.PlaySphere/            Shared UI project — all features live here
  Models/                  Observable domain models + generated placeholder art
  Services/                Interfaces + mocks, composition root, navigation,
                           dialogs, theming, static app-wide commands
  ViewModels/              One PageViewModel per screen + dialog view models
  Views/                   AXAML views (matched to view models by name)
  Controls/                Reusable controls (cover art, section header,
                           empty state, stat tile, loading skeletons)
  Styles/                  Palettes, tokens, icons, control styles, motion,
                           shared card templates
Fili.PlaySphere.Domain/             Domain models shared by frontend and content packs
Fili.PlaySphere.DemoContent/        Fictional demo universe (loaded via config.json)
Fili.PlaySphere.Stores/             Store backends (Steam, legendary, nile, GOG), OAuth, folder import
Fili.PlaySphere.Emulation/          Emulator-core abstractions (IEmulatorCore)
Fili.PlaySphere.Emulation.GameBoy/  Game Boy / Game Boy Color core
Fili.PlaySphere.Desktop/    Windows / macOS / Linux bootstrap
Fili.PlaySphere.Browser/    WebAssembly bootstrap
Fili.PlaySphere.Android/    Android bootstrap
Fili.PlaySphere.iOS/        iOS bootstrap
tst/
Fili.PlaySphere.UnitTests/  Headless UI tests (xunit v3, Avalonia.Headless) on the real App
```

## Architecture in brief

- **MVVM** with [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) source generators and compiled bindings (`x:DataType` everywhere)
- **Manual composition root** (`AppServices`) — no DI container by design; view models receive it by constructor
- **Navigation** — `NavigationService` keeps a back stack; top-level sections are cached singletons so filters and state survive switching, detail pages are pushed per visit
- **Dialogs** — overlay-based (`DialogService`), so they behave identically on desktop, mobile and browser
- **Item commands** — static `AppCommands` (`OpenGame`, `ToggleFavourite`, …) bound in shared DataTemplates via `{x:Static}` instead of fragile ancestor lookups
- **Theming** — the UI is MudBlazor, drawn by [Fili.MudAvalonia.Theme](https://www.nuget.org/packages/Fili.MudAvalonia.Theme): its type ramp, buttons, chips, cards, avatars, badges and drawer, its 4px radius and its control sizes, used through its classes; the app keeps looks of its own only where MudBlazor has no component. Palette ResourceDictionaries override the theme's colour tokens and are swapped at runtime; consume themed brushes with `DynamicResource`. The app's own animations live in a single detachable style set for the reduced-motion preference
- **Icons & artwork** — hand-drawn `StreamGeometry` icons and generated gradient/initials cover art; no icon packages, no external images

## Accessibility

- Visible focus rings and directional (d-pad/arrow) focus navigation throughout
- Gamepad navigation on desktop (read through SDL3, so a game-streaming client's virtual pad works too): D-pad or left stick to move, A to select, B or Guide to go back, Y to search, the shoulder buttons to jump between areas
- MudBlazor's control sizes; `AutomationProperties.Name` and a tooltip on all icon-only actions
- State is never conveyed by colour alone (chips pair colour with text, icons with shape)
- High-contrast theme and reduced-motion preference in **Settings → Appearance / Accessibility**

## Known limitations

- On the fictional demo games, "Play", "Export" and similar actions show explanatory dialogs; real play is through ROMs and store backends
- Settings persist in `config.json`; favourites, ratings and collections are in memory only and do not survive a restart
- Scroll position isn't preserved across navigation (section state is)
- Gamepads are read on desktop only; the browser, Android and iOS heads rely on whatever the platform maps to keys
