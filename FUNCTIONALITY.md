# Fili.PlaySphere — Functionality Registry

> **Keep this file current.** Whenever functionality is **added, removed or changed**, update this registry in the same change. It is the single source of truth for what the app can do and how real each capability is.

**Legend:** ✅ real · 🔶 simulated / mock (interface-first, real backend pluggable) · 🚧 partial

Last updated: 2026-12-18 (Avalonia 12.2.2 and Fili.MudAvalonia.Theme 1.2.1, the palettes setting its text and line colours; gamepad input through SDL3 on the Desktop head; net10.0)

---

## Shell & navigation

| Functionality | Status | Notes |
|---|---|---|
| Responsive shell (drawer / mini drawer / bottom nav + "More" sheet) | ✅ | Width classes: compact <720, medium <1160, wide. The drawer is the theme's MudDrawer, a `SplitView`: open on wide, the 56px mini drawer (icons only) on medium, gone on compact. Styles use `:is(UserControl)` and set the drawer's mode and open state, never local values — both are required for the classes to take effect |
| Back-stack navigation, cached top-level sections | ✅ | `NavigationService`; section state survives switching |
| Global search entry (Ctrl+K), Escape to dismiss/back | ✅ | |
| Application icon | ✅ | Approved icon on desktop, Android and browser; iOS asset catalog is present but not verified on a Mac |
| Downloads indicator with pending badge | ✅ | Counts simulated queue items; the count is the theme's MudBadge on the top bar's downloads icon and on the bottom nav, hidden at zero |
| Notifications / activity flyout | 🔶 | In-memory feed; real events (installs, syncs) publish into it. An overlay like the dialogs: focus moves in, Tab and the arrows stay in it, Escape or a click outside closes it and focus returns to the bell |
| Profile | 🔶 | Placeholder dialog, no accounts |
| Directional (XY / gamepad-style) focus navigation | ✅ | Disabled inside the emulator player |
| **Gamepad navigation** (Desktop head) | ✅ | Every connected pad, read through SDL3 (`ppy.SDL3-CS`, `SdlGamepadService`), including the virtual pad a streaming client (Moonlight via Sunshine) creates. `GamepadNavigator` turns buttons into the keys the UI already handles, marked `KeyDeviceType.Gamepad`: D-pad / left stick = arrows (repeat while held), South (A) = Enter, East (B) and Guide = Escape, North (Y) = Ctrl+K search, shoulders = Shift+Tab / Tab; the first direction with nothing focused lands on the first control. Ignored while the window is inactive. Browser/Android/iOS have no service yet (`NullGamepadService`). Not yet tried with a physical pad or through Moonlight (`GamepadNavigatorTests`) |
| Overlay dialog system (keyboard/touch/mouse dismissable) | ✅ | Confirm, message, collection edit, select games, download options, save details, welcome. Every overlay (dialog, More sheet, notifications) holds the keyboard: focus moves into it, Tab/Shift+Tab cycle inside it skipping buttons whose command cannot run, unhandled arrow/D-pad presses stay inside it, focus returns on close; keyboard moves show the theme's focus ring (`ShellDrawerTests`) |
| Heroic-style grouped sidebar | ✅ | Account block at top, then LIBRARY / STORES / MANAGE groups and pinned footer utilities. Each group is the theme's MudNavMenu (`nav` on a `TreeView`) fed by `MainViewModel` (`LibraryNavItems`, `StoreMenu`, `ManageMenu`, `LinkMenu`); the active link is always the section on screen, and a row runs on a click, Enter or Space, never because an arrow key passed over it (`MainView.axaml.cs`, pinned by `ShellDrawerTests`) |
| Sidebar store links (one row per storefront), folding under the Stores group | ✅ | Stores is a MudNavGroup: "All stores" (the Stores section), then Steam / Epic / GOG / Amazon straight to their store page, status in the tooltip; the list follows `StoreService.Stores`, so it follows detection; the group's own arrow folds it away like Heroic’s store submenu (`IsStoreListExpanded`) |
| Sidebar community/support menus after the last separator | ✅ | Documentation, Community, Report a problem, Support the project, then Quit — the same set Heroic puts there. Targets live in `AppLinks` and currently point at the reference project (Heroic) until Fili.PlaySphere has its own pages; opening is fail-soft (shows the address if no browser) |
| Sidebar footer: version line + collapse toggle | ✅ | Version click opens the About/what-is-new dialog (Heroic uses the version line for its changelog); Quit only on desktop lifetimes; the line carries the "Data Test" marker in Debug_DataTest builds |
| Manual sidebar collapse (mini drawer on any width) | ✅ | Toggle in the sidebar footer; independent of the width classes, arrow flips direction |

## Console library (fictional demo universe)

> These screens only have data in a `Debug_DataTest` build — see [Build configurations](#build-configurations). `Debug`/`Release` start empty.

| Functionality | Status | Notes |
|---|---|---|
| Library browsing: grid/list, search, sort | ✅ UI | Data comes from the demo content pack |
| **Installed store games listed in the library** | ✅ | Library shows an "Installed" section with every installed/local store game (Steam, Epic, GOG, Amazon, folder imports) above the console games, the way Heroic keeps one library; search and the favourites chip apply, console/genre/year filters hide it rather than pretend to match |
| **Real store artwork on cards** | ✅ | Steam library art from the public CDN by appid, Epic keyImages from legendary metadata, GOG **portrait box art** via the v2 games API using the `GogNet` SDK (`gog:<productId>` token resolved outside the offline backends, v1 tile logo as fallback), plus any artwork already in the install folder. Generated gradient+initials stays as the fallback. Store cards use a portrait cover area, since box art is portrait |
| Artwork cache + toggle | ✅ | Decoded to 360px, cached under `<app-data>/covers`, 4 concurrent fetches, every failure soft. Settings → Stores → "Download store artwork" (`DownloadCoverArt`, default on); anonymous CDN/metadata requests only, never an account endpoint |
| GOG API client (`GogNet`) | ✅ | The `GogNet` package: public, anonymous endpoints only. Referenced by path until published to NuGet |
| Store backends detected at startup | ✅ | `AppServices` kicks off the idempotent, offline-only `DetectBackendsAsync`, so the library lists installed games without visiting Stores first; account libraries stay gated on `AutoSyncStoresOnLaunch` |
| Filters: console, genre, release period, favourites, installed, recently played | ✅ UI | |
| Favourites + automatic Favourites/Recently Played collections | ✅ | In-memory |
| Game details (hero, rating, achievements/saves summaries, screenshots, related, tech info) | ✅ UI | Screenshots are generated placeholder art |
| Personal star rating | ✅ | In-memory |
| Play (fictional games) | 🔶 | Explanatory dialog; real play is via ROMs (see Emulation) |
| Dev-state previews: Loading / Empty / Error / Offline | ✅ | Settings → Developer, rendered on Library screen |
| Dev launch overrides | ✅ | `PFS_START_SECTION=<nav title>` opens straight to a section, `PFS_SKIP_WELCOME=1` skips the welcome overlay, `PFS_COLLAPSE_SIDEBAR=1` starts with the sidebar collapsed to its rail — for UI verification/screenshots |

## Consoles

| Functionality | Status | Notes |
|---|---|---|
| Console browser + per-console details (stats, shelves, scoped search/sort) | ✅ UI | |
| Emulator configuration / controller profile summaries | 🔶 | Mock values on demo consoles; real cores listed in Settings |

## Stores (Heroic-style + Steam)

| Functionality | Status | Notes |
|---|---|---|
| Store integrations: Steam, Epic Games Store, GOG, Amazon Games | ✅/🔶 | Real backends when detected; simulated fallback otherwise |
| Backend detection (probed on Stores screen; status shown per store) | ✅ | `Fili.PlaySphere.Stores` project |
| **Steam: local client integration** | ✅ | Parses libraryfolders.vdf / appmanifest_*.acf / loginusers.vdf (own VDF parser); installed games, sizes, last-played, account |
| **Steam: launching** | ✅ | `steam://rungameid/<appid>` protocol |
| Steam: full (not-installed) library listing | ❌ planned | Needs Steam Web API key |
| **Epic: legendary integration** | ✅ | Reads legendary's config (user.json, installed.json, metadata/) for account + owned/installed games; launches via `legendary launch` |
| **Epic: in-app OAuth sign-in** | ✅ | Real authorization-code flow (system browser + code paste), token persistence/refresh, owned library via launcher assets + catalog API. **Verified live** — signed in and fetched a 513-game library |
| **GOG: local install integration** | ✅ | Scans goggame-*.info manifests (GOG Galaxy/gogdl folders + GOG_GAMES_PATH); DRM-free direct exe launch |
| **GOG: in-app OAuth sign-in** | 🚧 | Same flow as Epic, endpoints per gogdl (embed.gog.com + api.gog.com). **Not yet exercised against live GOG servers** |
| **GOG/Epic: offline folder import — no store connection needed** | ✅ | Add any folder; each subfolder imported using goggame-*.info when present, otherwise heuristic exe detection (skips uninstallers/redists/installers). Works while signed out; persisted in config.json |
| Folder scan handles nested layouts | ✅ | Searches `root/<game>` and `root/<group>/<game>`; distinguishes container folders from games (a lone `bin/`-style child keeps the parent as the game); skips `.egstore`/redist/system folders |
| Store-specific folder-import guidance | ✅ | GOG mentions goggame manifests/DRM-free; Epic describes plain-folder exe detection — no cross-store wording |
| Cancelling the folder picker is silent | ✅ | Cancel is distinguished from "folder has no local path" (`PickedFolder`) |
| **Local operations never touch a store account** | ✅ | Folder add/remove/rescan run with `includeAccountLibrary: false`: no network, no stored-session use, connection/sign-in state untouched. Backend `ProbeAsync` is offline-only (no token refresh) |
| Contacting a signed-in account at launch is opt-in | ✅ | `AutoSyncStoresOnLaunch` in config.json, **default off**, toggle in Settings → Stores; a stored session is still shown, but its library is only fetched on explicit "Refresh library" |
| **Local/offline games require no connection, account or internet** | ✅ | Local installs + folder imports are auto-imported at startup and always listed; store shows "Local games only" and is *not* marked connected |
| **GOG/Epic: run imported exe directly** | ✅ | Folder-imported and DRM-free games launch their executable with no store/CLI/internet involved |
| Offline games survive sign-out / "Remove library" | ✅ | Only account-derived entries are dropped; remove the folder to drop its games |
| Rescan offline folders | ✅ | Available any time, connected or not |
| Backend isolation: path overrides never read machine-wide state | ✅ | Applies to Steam root, CLI config dirs **and** the OAuth token store (in-memory when overridden) |
| Token storage security | 🚧 | Sessions are plain JSON in app-data; OS credential store (DPAPI/Keychain/libsecret) is follow-up work |
| **Amazon: nile integration** | ✅ | Reads nile's config (user.json, library.json, installed.json); launches via `nile launch` |
| Amazon: in-app sign-in | ❌ external | Run `nile auth --login` in a terminal |
| Real entitlement import (connect/sync replaces demo data for that store) | ✅ | Deterministic generated cover art; "Real entitlement" badge |
| Automated installs through backends | ❌ planned | Real games show an explanatory dialog; demo games use the simulated installer |
| Honest per-state labelling: "Import library / Re-import / Remove library" (real) vs "Connect (demo) / Sync (demo)" (simulated) | ✅ | "Connect" is never shown for something that doesn't reach the store; status badges, hints, dialogs and notifications match |
| Connect / disconnect accounts (simulated fallback) | 🔶 | For stores without a detected backend; labelled "(demo)" throughout |
| Library sync per store | ✅/🔶 | Real re-import when backend present; simulated otherwise |
| Store entitlements list per store (search, sort, filters: installed/favourites) | ✅ | |
| Install / cancel / uninstall (demo games) | 🔶 | Simulated progress timer + completion notification |
| Store game details page (actions, progress, tech info incl. DRM status, more-from-store) | ✅ UI | |
| Stores section dashboard (connection stats, store cards with backend status) | ✅ UI | Also surfaced on Home ("Your stores") and in global search |
| Store cards use icon actions | ✅ | Sign in / import / refresh / add-folder / sign-out are filled MudIconButtons (`icon filled flat`; the main action primary, sign-out's icon in error), because labels like "Sign in to Epic Games Store" cannot fit a card; each carries a tooltip + `AutomationProperties.Name`. Exactly one status chip per card; long text trims with a tooltip |
| Store settings (auto-sync toggle, install path) | 🔶 | Placeholders |

## Emulation

| Functionality | Status | Notes |
|---|---|---|
| Core abstraction (`IEmulatorCore`): frames, framebuffer, input, battery RAM | ✅ | `Fili.PlaySphere.Emulation` |
| Game Boy / Game Boy Color core (SM83, MBC1/2/3/5, scanline PPU, timer, joypad, HDMA, double speed) | ✅ | Not yet validated against hardware test ROMs |
| Game Boy APU (sound) | 🚧 | Registers stubbed, no synthesis |
| MBC3 real-time clock | 🚧 | Stubbed (reads zero) |
| Open ROM via file picker (.gb/.gbc) | ✅ | Home hero + Consoles empty state |
| Player screen: ~59.7 fps loop, pixel-perfect scaling, FPS counter, pause/reset | ✅ | |
| Input: keyboard (arrows/Z/X/Enter/Space, P pause, R reset) + on-screen touch pad | ✅ | |
| Input: gamepad (Desktop head) | ✅ | The player captures the pad while on screen: D-pad / left stick, East = A, South = B (by position, as on the hardware), Start, Back = Select; Guide leaves the game. Buttons are let go when the player is left |
| Battery-backed cartridge saves persisted per ROM | ✅ | `.sav` files in app-data; fail-soft on browser |
| Save states | ❌ planned | |
| Game Boy Advance core | ❌ planned | Separate ARM core project |

## Downloads (console games)

| Functionality | Status | Notes |
|---|---|---|
| Queue with Active/Queued/Completed/Failed tabs, per-item and global actions | ✅ UI | |
| Progress/speed/ETA simulation, 2-slot concurrency, queue promotion | 🔶 | `DownloadService`, no network |
| Storage summary, Wi-Fi-only toggle | 🔶 | Mock values |

## Saves / Achievements / Collections / Search

| Functionality | Status | Notes |
|---|---|---|
| Saves grouped by game; restore/export/delete; sync states incl. conflict | 🔶 | Demo data; details dialog |
| Achievements dashboard (completion, rarity, hidden, progress, by console/game) | ✅ UI | Demo data |
| Collections: built-in + user CRUD, add/remove games, sorting | ✅ | In-memory |
| Global search across games, store games, consoles, collections, achievements | ✅ | Recent + suggested searches |

## Settings & configuration

| Functionality | Status | Notes |
|---|---|---|
| Themes: arcade dark + high contrast, live swap | ✅ | Both palettes also override the `Fili*` tokens of **Fili.Theme.MudAvalonia**, so the shared control themes follow the swap instead of staying cyan in an accessible run; each colour carries its hover, darken and lighten shades (derived as MudBlazor derives them) and contrast text, so hovered and pressed states stay in the palette's colour. The theme's keyboard focus ring follows the palette too: 3px arcade cyan over a dark inner stroke in Arcade Dark (holds on light cover art), 4px of white in high contrast |
| The UI is MudBlazor, from `Fili.MudAvalonia.Theme` | ✅ | The theme, from nuget.org (1.2.1, pinned in `Directory.Packages.props`), draws every control, and the app uses its classes rather than looks of its own: MudText's type ramp (`h4`-`h6`, `subtitle1/2`, `caption`, `overline`, at the theme's sizes and weights; captions and overlines are grey supporting text, text-secondary, given by the app as MudBlazor has them in no colour of their own), MudButton's variants (`filled primary`, `outlined`, text, `filled error`), MudIconButton and MudToggleIconButton (favourite hearts, library view modes), MudFab (a game card's play and download), MudChip (filters, search terms, and static status tags as `chip` on a `ContentControl`), MudCard and MudPaper, MudAvatar (profile, store initials, achievements, empty states), MudBadge (pending counts), MudAlert (dialog errors, the theme's 50px one-line alert with its 22px icon), MudOverlay (the dialog and More-sheet scrims), MudAppBar (the dense top bar), MudSkeleton, MudProgressLinear, MudDivider and the drawer's MudNavMenu. MudBlazor's 4px radius, control sizes and font weights throughout; icons are `PathIcon`s, the app's glyphs drawn in MudIcon's 24px viewBox and sized by the theme's icon classes (24px, `small` 20, `large` 36; `start-icon` in buttons, chips and field adornments). Colour stays this app's Arcade Dark and high-contrast palettes. Action labels are uppercase as MudButton's are; buttons that show a value (the search-field buttons, the profile, the version line, the bottom nav) keep their case through `FiliButtonTextTransform`. Hover, focus and press are the theme's state layer everywhere, and a selected bottom-nav destination or view mode is the theme's `primary`; no app style reaches into a theme template part. The app's own looks are only those MudBlazor has no component for: the dialog paper, the star rating, the clickable card, the on-screen pad |
| Reduced-motion preference | ✅ | Sets the theme's `FiliReducedMotion`, which stops the theme's own animations and transitions (ripple, popup fades, skeleton pulse, state-layer fades) except an indeterminate progress indicator's, and detaches the app's own motion (`Styles/Motion.axaml`: the card press scale) |
| Language selector | 🔶 | UI only, no localisation |
| Emulator core list (real cores + demo cores) | ✅ | |
| Demo content toggle → `config.json` (`LoadDemoContent`) | ✅ | Debug_DataTest builds only (hidden in Debug/Release); applies on restart; app runs empty without it |
| Persisted config file in app-data | ✅ | Trim-safe source-generated JSON, fail-soft on browser |

## Build configurations

| Configuration | Status | Notes |
|---|---|---|
| `Debug` / `Release` | ✅ | App-data folder `%AppData%\FiliPlaySphere`; **no demo content** — empty library, real stores/ROMs only |
| `Debug_DataTest` | ✅ | Debug-equivalent build (DEBUG/TRACE, no optimisation, DevTools) that isolates **all** persisted data in `%AppData%\FiliPlaySphere.DataTest` — config.json, battery saves, store sessions. Also the only configuration that loads the demo universe. Desktop window title gets a "— Data Test" suffix. Own `bin`/`obj` folders, so it never overwrites Debug output |
| Shared config properties in `Directory.Build.props` | ✅ | Declares `Configurations` for every project and restates the SDK's debug defaults + the `DATATEST` constant (the SDK only applies them to a configuration literally named `Debug`) |
| Data-test isolation is compile-time | ✅ | `AppConfig.AppDataFolderName` / `AppConfig.IsDataTest` and `TokenStore.AppDataFolderName` switch on `#if DATATEST`; browser head has no persistent filesystem, so isolation is a no-op there |
| Headless UI tests | ✅ | `tst/Fili.PlaySphere.UnitTests` (xunit v3, Avalonia.Headless) runs the real `App` without a display: the drawer's mode per width, the active link, activation versus selection, and value buttons keeping their case. `dotnet test Fili.PlaySphere.sln` |
| Headless screenshot mode | ✅ | `dotnet run --project src/Fili.PlaySphere.Desktop -c Debug_DataTest -- --capture <dir> [--high-contrast] [--width <px>]` renders **every** sidebar section to PNG (under the high-contrast palette with `--high-contrast`; at another window width, e.g. 400 for the compact shell, with `--width`) with no display and exits. Drives `MainViewModel.OpenSectionByTitle` directly, so it needs no window, no interactive session and no input injection — the reason it exists is that synthetic clicks and `SendKeys` fail outright in a non-interactive session. Overlaps the `PFS_START_SECTION` override below, which does the same job one section at a time in a real window; prefer this for sweeping every screen, especially when diffing the UI across a bump of the shared theme, which restyles controls here without this repo changing at all |

## Content packs

| Functionality | Status | Notes |
|---|---|---|
| `ILibraryContentSource` interface (games, consoles, collections, achievements, saves, downloads, notifications, store games/accounts) | ✅ | `Fili.PlaySphere.Domain` |
| Demo universe pack (22 console games, 6 consoles, 15 store games, …) | ✅ | `Fili.PlaySphere.DemoContent`; loads **only in Debug_DataTest builds**, then config-gated |

## Platform targets

| Target | Status | Notes |
|---|---|---|
| Desktop (Windows/macOS/Linux) | ✅ | net10.0 |
| Browser (WebAssembly) | ✅ builds | net10.0-browser; no persistent filesystem |
| Android | ✅ builds | net10.0-android (API 36) |
| iOS | ✅ compiles | net10.0-ios; deploy needs a Mac |
