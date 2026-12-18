# What Fili.PlaySphere does today

What exists, area by area. Planned work is in [plan.md](plan.md); the reasons are in
[decisions.md](decisions.md). ✅ built and checked by a test or a recorded live run · ⚠️ built, but
not yet run where it must run, or with no test and no recorded run (the row says which) · ⬜ not
built (only while a row explains a limit).

**Update this file in the same change as the code** whenever functionality is added, removed or
changed. Nothing has been released; "Since" is the date the work was committed. A row marked
*simulated* is a mock behind a service interface, with a real backend pluggable later.

Tests: 105 headless UI tests in `tst/Fili.PlaySphere.UnitTests` (xunit v3 under VSTest,
Avalonia.Headless, the real `App`): `ShellDrawerTests`, `ThemeAdoptionTests`, `ThemeStateTests`,
`PaletteTokenTests`, `GamepadNavigatorTests`. The stores, the Game Boy core and the library
screens have no tests of their own.

## Shell and navigation — `src/Fili.PlaySphere`

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ✅ | Responsive shell | Width classes: compact <720, medium <1160, wide. The drawer is the theme's MudDrawer, a `SplitView`: open on wide, the 56px mini drawer (icons only) on medium, gone on compact, where a bottom nav and a "More" sheet take over. Styles use `:is(UserControl)` and set the drawer's mode and open state, never local values; both are required for the classes to take effect. | `Views/MainView.axaml`, `ViewModels/MainViewModel.cs` | `ShellDrawerTests` (`TheWidthPicksTheDrawersMode`) | 2026-07-28; drawer on the theme's nav menu 2026-10-23 |
| ⚠️ | Back-stack navigation, cached top-level sections | `NavigationService`; section state and filters survive switching, detail pages are pushed per visit. Pages get `OnDeactivated()` (pause and save battery on navigate-away). | `Services/NavigationService.cs`, `ViewModels/PageViewModel.cs` | No test of its own (exercised by `GuideLeavesThePlayer`) | 2026-07-28 |
| ⚠️ | Global search entry (Ctrl+K), Escape to dismiss or go back | | `Views/MainView.axaml.cs` | No test of its own | 2026-07-28 |
| ⚠️ | Application icon | The Fili icon on every head: desktop window and executable (`.ico`), Android launcher, splash and the Android 12+ splash icon, the browser favicon, an iOS app icon set. | `src/Fili.PlaySphere/Assets/fili-icon.*`, the heads' manifests and csproj files | Desktop and browser builds; not run on an Android device, iOS not built on a Mac | 2026-12-18 |
| ✅ | Downloads indicator with pending badge | Counts simulated queue items; the count is the theme's MudBadge on the top bar's downloads icon and on the bottom nav, hidden at zero. | `Views/MainView.axaml` | `ThemeAdoptionTests` (`ThePendingDownloadsCountIsAMudBadge`, `ABadgeCountIsNullAtZero`) | 2026-07-28 |
| ✅ | Notifications / activity flyout | *Simulated:* an in-memory feed; real events (installs, syncs) publish into it. An overlay like the dialogs: focus moves in, Tab and the arrows stay in it, Escape or a click outside closes it and focus returns to the bell. | `Services/INotificationService.cs`, `Views/MainView.axaml` | `ShellDrawerTests` (`TheNotificationsPopoverHoldsFocusUntilEscapeClosesIt`) | 2026-07-28; focus 2026-11-05 |
| ⚠️ | Profile | *Simulated:* a placeholder dialog, no accounts. | `Views/MainView.axaml` | No test | 2026-07-28 |
| ⚠️ | Directional (XY, gamepad-style) focus navigation | Arrow keys and D-pad move focus everywhere; disabled inside the emulator player so arrows reach the game. | `Views/MainView.axaml`, `Views/PlayerView.axaml` | No test of its own (`GamepadNavigatorTests` rely on it) | 2026-07-28 |
| ✅ | Overlay dialog system | Confirm, message, collection edit, select games, download options, save details, store sign-in, welcome; dismissable by keyboard, touch or mouse. Every overlay (dialog, More sheet, notifications) holds the keyboard: focus moves in, Tab/Shift+Tab cycle inside it skipping buttons whose command cannot run, unhandled arrow or D-pad presses stay inside, focus returns on close; keyboard moves show the theme's focus ring. | `Services/DialogService.cs`, `ViewModels/Dialogs/`, `Views/Dialogs/` | `ShellDrawerTests` (`TabInsideADialogShowsTheFocusRing`, `TabStepsOverAButtonWhoseCommandCannotRun`, `ArrowKeysStayInsideTheMoreSheet`, `ClosingAnOverlayFallsBackWhenItsOpenerIsDisabled`) | 2026-07-28; focus 2026-11-05 |
| ✅ | Heroic-style grouped sidebar | Account block at top, then LIBRARY / STORES / MANAGE groups and pinned footer utilities. Each group is the theme's MudNavMenu (`nav` on a `TreeView`) fed by `MainViewModel` (`LibraryNavItems`, `StoreMenu`, `ManageMenu`, `LinkMenu`); the active link is always the section on screen, and a row runs on a click, Enter or Space, never because an arrow key passed over it. | `Views/MainView.axaml(.cs)`, `ViewModels/MainViewModel.cs`, `ViewModels/NavItem.cs` | `ShellDrawerTests` (`TheActiveLinkIsTheSectionOnScreen`, `SelectionThatWasNotAnActivationSnapsBack`, `EnterOnALinkOpensItsSection`) | 2026-09-10; nav menu 2026-10-23 |
| ✅ | Sidebar store links, folding under the Stores group | Stores is a MudNavGroup: "All stores" (the Stores section), then Steam / Epic / GOG / Amazon straight to their store page, status in the tooltip; the list follows `StoreService.Stores`, so it follows detection; the group's arrow folds it away like Heroic's store submenu (`IsStoreListExpanded`). | `ViewModels/MainViewModel.cs` | `ShellDrawerTests` (`TheAllStoresLinkIsActiveInsideItsGroup`, `EnterOnAStoreLinkOpensThatStore`) | 2026-09-10 |
| ⚠️ | Sidebar community and support menus | After the last separator: Documentation, Community, Report a problem, Support the project, then Quit, the set Heroic puts there. Targets live in `AppLinks` and point at the reference project (Heroic) until the app has pages of its own (Q2); opening is fail-soft (shows the address if there is no browser). | `Services/AppLinks.cs`, `ViewModels/SidebarAction.cs` | No test | 2026-09-10 |
| ⚠️ | Sidebar footer: version line and collapse toggle | The version opens the About / what is new dialog (Heroic uses the version line for its changelog); Quit only on desktop lifetimes; the line carries the "Data Test" marker in `Debug_DataTest` builds. | `Views/MainView.axaml`, `ViewModels/MainViewModel.cs` | No test | 2026-09-10 |
| ✅ | Manual sidebar collapse (mini drawer on any width) | Toggle in the sidebar footer, independent of the width classes; its arrow flips direction. | `ViewModels/MainViewModel.cs` | `ShellDrawerTests` (`CollapsingTheSidebarClosesTheDrawerOnAWideWindow`, `TheProfileButtonFitsTheMiniDrawer`) | 2026-09-10 |
| ⚠️ | Dev launch overrides | `PFS_START_SECTION=<nav title>` opens straight to a section, `PFS_SKIP_WELCOME=1` skips the welcome overlay, `PFS_COLLAPSE_SIDEBAR=1` starts with the sidebar collapsed to its rail; for UI verification and screenshots. | `ViewModels/MainViewModel.cs` | No test | 2026-07-30 |

## Gamepad — Desktop head

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ⚠️ | Gamepad navigation | Every connected pad, read through SDL3 (`ppy.SDL3-CS`) on a thread of its own, gamepad subsystem only, pads merged, left stick as D-pad, including the virtual pad a streaming client (Moonlight via Sunshine) creates. `GamepadNavigator` turns buttons into the keys the UI already handles, marked `KeyDeviceType.Gamepad`: D-pad / left stick = arrows (repeating while held), South (A) = Enter, East (B) and Guide = Escape, North (Y) = Ctrl+K search, shoulders = Shift+Tab / Tab; the first direction with nothing focused lands on the first control. Ignored while the window is inactive. | `src/Fili.PlaySphere.Desktop/SdlGamepadService.cs`, `src/Fili.PlaySphere/Services/Gamepad/` | `GamepadNavigatorTests` (the navigator, on the headless platform); SDL initialises on the development machine. **Not yet tried with a physical pad, through Moonlight, or on Linux**, and `SdlGamepadService` itself has no test | 2026-12-18 (built 2026-11-09) |
| ✅ | Gamepad in the player | The player captures the pad while on screen: D-pad / left stick, East = A, South = B (by position, as on the hardware), Start, Back = Select; Guide always leaves the game. Buttons are let go when the player is left. | `ViewModels/PlayerViewModel.cs` | `GamepadNavigatorTests` (`ThePlayerTakesFaceButtonsByPositionAndLetsGoOnLeaving`, `GuideLeavesThePlayer`, `ACaptureTakesEveryButtonButGuide`) | 2026-12-18 |

**Limits:** the browser, Android and iOS heads have no gamepad service (`NullGamepadService`) and
rely on whatever the platform maps to keys.

## Library — `src/Fili.PlaySphere`

The console library's data is the fictional demo universe, which only a `Debug_DataTest` build
loads (see [Build configurations](#build-configurations)); `Debug` and `Release` start empty.

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ⚠️ | Library browsing: grid or list, search, sort | Data comes from the demo content pack. | `ViewModels/LibraryViewModel.cs`, `Views/LibraryView.axaml` | No test | 2026-07-28 |
| ⚠️ | Installed store games listed in the library | An "Installed" section with every installed or local store game (Steam, Epic, GOG, Amazon, folder imports) above the console games, the way Heroic keeps one library; search and the favourites chip apply, console / genre / year filters hide it rather than pretend to match. Rebuilds when `StoreService.Games` changes. | `ViewModels/LibraryViewModel.cs` (`InstalledStoreGames`) | No test | 2026-09-10 |
| ⚠️ | Real store artwork on cards | Steam library art from the public CDN by appid, Epic `keyImages` from legendary metadata, GOG **portrait box art** through the v2 games API with the `GogNet` package (`gog:<productId>` token resolved outside the offline backends, v1 tile logo as fallback), plus any artwork already in the install folder. Generated gradient and initials stay underneath as the fallback. Store cards use a portrait cover area. | `Services/CoverImageService.cs`, `Controls/CoverArtView`, `src/Fili.PlaySphere.Stores/LocalArtwork.cs` | No test | 2026-09-10 |
| ⚠️ | Artwork cache and toggle | Decoded to 360px, cached under `<app-data>/covers`, 4 concurrent fetches, every failure soft. Settings → Stores → "Download store artwork" (`DownloadCoverArt`, default on); anonymous CDN and metadata requests only, never an account endpoint. | `Services/CoverImageService.cs`, `Services/AppConfig.cs` | No test | 2026-09-10 |
| ✅ | GOG API client | The `GogNet` package from nuget.org (2.0.0.1, in `Directory.Packages.props`): GOG's public, anonymous endpoints only; account OAuth stays in `Fili.PlaySphere.Stores/Auth`. | `Services/CoverImageService.cs` | Builds and restores from nuget.org with no NU1903 advisory | 2026-09-10; package 2026-12-18 |
| ⚠️ | Store backends detected at startup | `AppServices` starts the idempotent, offline-only `DetectBackendsAsync`, so the library lists installed games without visiting Stores first; account libraries stay gated on `AutoSyncStoresOnLaunch`. | `Services/AppServices.cs`, `Services/StoreService.cs` | No test | 2026-09-10 |
| ⚠️ | Filters: console, genre, release period, favourites, installed, recently played | UI over the demo data. | `ViewModels/LibraryViewModel.cs` | No test (`AFilterChipKeepsItsCaseWhereAnActionLabelIsUppercase` checks only the chip's case) | 2026-07-28 |
| ⚠️ | Favourites and the automatic Favourites / Recently Played collections | In memory only. | `Services/LibraryService.cs` | No test | 2026-07-28 |
| ⚠️ | Game details | Hero, rating, achievements and saves summaries, screenshots, related games, tech info. Screenshots are generated placeholder art. | `ViewModels/GameDetailsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Personal star rating | In memory only. | `ViewModels/GameDetailsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Play (fictional games) | *Simulated:* an explanatory dialog; real play is through ROMs (Emulation, below). | `Services/AppCommands.cs` | No test | 2026-07-28 |
| ⚠️ | Dev-state previews: Loading / Empty / Error / Offline | Settings → Developer switches `ILibraryService.DevState`, rendered by the Library screen. | `Services/ILibraryService.cs`, `ViewModels/SettingsViewModel.cs` | No test | 2026-07-28 |

## Consoles

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ⚠️ | Console browser and per-console details | Stats, shelves, scoped search and sort. | `ViewModels/ConsolesViewModel.cs`, `ViewModels/ConsoleDetailsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Emulator configuration and controller profile summaries | *Simulated:* mock values on the demo consoles; the real cores are listed in Settings. | `ViewModels/ConsoleDetailsViewModel.cs` | No test | 2026-07-28 |

## Stores — `src/Fili.PlaySphere.Stores`

Heroic-style, plus Steam. `StoreService` owns the four canonical stores; a store with a detected
backend imports and launches real games, and one without falls back to a simulated flow with
fictional entitlements, labelled "(demo)". Two rules run through it (C2, C3): local operations
never reach a store account, and local games never need a store connection. Details in
`.claude/rules/stores.md`.

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ⚠️ | Backend detection | Probed at startup and on the Stores screen, status shown per store. `ProbeAsync` is offline-only (no token refresh). | `IStoreBackend.cs`, `CliLocator.cs`, `src/Fili.PlaySphere/Services/StoreService.cs` | No test | 2026-07-29 |
| ⚠️ | Steam: local client | Parses `libraryfolders.vdf`, `appmanifest_*.acf` and `loginusers.vdf` with its own VDF parser: installed games, sizes, last played, account. Launches through `steam://rungameid/<appid>`. | `SteamBackend.cs`, `VdfParser.cs` | No test | 2026-07-29 |
| ⚠️ | Epic: legendary | Reads legendary's config (`user.json`, `installed.json`, `metadata/`) for the account and owned and installed games; launches with `legendary launch`. | `LegendaryBackend.cs` | No test | 2026-07-29 |
| ✅ | Epic: in-app OAuth sign-in | Authorization-code flow (system browser, then the code pasted back), token persistence and refresh, owned library from launcher assets and the catalog API. | `Auth/EpicAuthenticator.cs`, `Auth/TokenStore.cs` | **Live:** signed in and fetched a 513-game library (README); no test | 2026-07-30 |
| ⚠️ | GOG: local installs | Scans `goggame-*.info` manifests (GOG Galaxy and gogdl folders, plus `GOG_GAMES_PATH`); launches the DRM-free executable directly. | `GogBackend.cs` | No test | 2026-07-29 |
| ⚠️ | GOG: in-app OAuth sign-in | The same flow as Epic, endpoints per gogdl (embed.gog.com, api.gog.com). | `Auth/GogAuthenticator.cs` | **Not yet run against the live GOG servers**; no test | 2026-07-30 |
| ⚠️ | Amazon: nile | Reads nile's config (`user.json`, `library.json`, `installed.json`); launches with `nile launch`. Sign-in is outside the app (`nile auth --login`). | `NileBackend.cs` | No test | 2026-07-29 |
| ⚠️ | Offline folder import (GOG, Epic), no store connection needed | Add any folder; each subfolder is imported from its `goggame-*.info` when present, otherwise by detecting the game's executable (skipping uninstallers, redistributables and installers). Works signed out; persisted in `config.json`. Searches `root/<game>` and `root/<group>/<game>`, tells container folders from games (a lone `bin/`-style child keeps the parent as the game), skips `.egstore`, redist and system folders. Guidance text per store (GOG mentions manifests, Epic plain-folder detection). Cancelling the picker is silent (`PickedFolder`). | `OfflineFolderScanner.cs`, `src/Fili.PlaySphere/Services/FilePickerService.cs` | No test | 2026-07-30 |
| ⚠️ | Local operations never touch a store account | Folder add, remove and rescan run with `includeAccountLibrary: false`: no network, no stored session, sign-in state untouched. (C2) | `StoreService.cs`, the backends | No test | 2026-07-30 |
| ⚠️ | Contacting a signed-in account at launch is opt-in | `AutoSyncStoresOnLaunch` in `config.json`, **off by default**, toggled in Settings → Stores; a stored session is still shown, but its library is fetched only on "Refresh library". (C2) | `Services/AppConfig.cs`, `Services/StoreService.cs` | No test | 2026-07-30 |
| ⚠️ | Local games need no connection, account or internet | Local installs and folder imports are imported automatically at startup and always listed; the store shows "Local games only" and is not marked connected. Folder-imported and DRM-free games launch their executable directly, with no store, CLI or internet. They survive sign-out and "Remove library"; only removing the folder drops them. "Rescan" is available any time. (C3) | `StoreService.cs` | No test | 2026-07-30 |
| ⚠️ | Backend isolation | A path override never reads machine-wide state: the Steam root, the CLI config folders and the OAuth token store (in memory when overridden). | the backends, `Auth/TokenStore.cs` | No test | 2026-07-30 |
| ⚠️ | Token storage | Sessions are plain JSON in app-data; the OS credential store is planned. | `Auth/TokenStore.cs` | No test | 2026-07-30 |
| ⚠️ | Real entitlement import | Connect or sync replaces that store's demo games with the real ones; deterministic generated cover art and a "Real entitlement" badge (`StoreGame.IsReal`, `LaunchTarget`). | `Services/StoreService.cs` | No test | 2026-07-29 |
| ⚠️ | Honest labels per state | "Import library / Re-import / Remove library" for a real backend, "Connect (demo) / Sync (demo)" for a simulated one; "Connect" is never shown for something that does not reach the store. Status badges, hints, dialogs and notifications match. | `ViewModels/StoresViewModel.cs`, `ViewModels/StoreDetailsViewModel.cs` | No test | 2026-07-30 |
| ⚠️ | Simulated store flows | *Simulated:* connect and disconnect, library sync, install / cancel / uninstall of demo games (a progress timer and a completion notification), store settings (auto-sync and install path placeholders). | `Services/StoreService.cs` | No test | 2026-07-28 |
| ⚠️ | Store entitlement lists | Per store: search, sort, filters (installed, favourites). | `ViewModels/StoreDetailsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Store game details | Actions, progress, tech info including DRM status, more from the store. | `ViewModels/StoreGameDetailsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Stores dashboard | Connection stats and store cards with backend status; also on Home ("Your stores") and in global search. | `ViewModels/StoresViewModel.cs`, `ViewModels/HomeViewModel.cs` | No test | 2026-07-28 |
| ✅ | Store cards use icon actions | Sign in, import, refresh, add folder and sign out are filled MudIconButtons (`icon filled flat`; the main action primary, sign-out's icon in error), because labels like "Sign in to Epic Games Store" cannot fit a card; each has a tooltip and `AutomationProperties.Name`. One status chip per card; long text trims with a tooltip. | `Views/StoresView.axaml` | `ThemeAdoptionTests` (`AStatusIsAStaticChip`, `CardsAndTheirActionsTakeTheThemesRadius`) | 2026-10-24 |

**Limits:** Steam lists installed games only (the full library needs a Web API key); Amazon has no
in-app sign-in; real games are not installed through the backends (an explanatory dialog shows
instead); tokens are not in the OS credential store. All planned in [plan.md](plan.md).

## Emulation — `src/Fili.PlaySphere.Emulation*`

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ⚠️ | Core abstraction | `IEmulatorCore`: frame stepping, 0xAARRGGBB framebuffer, `EmulatorButton` input, battery-RAM persistence. No Avalonia dependency. | `src/Fili.PlaySphere.Emulation/` | No test of its own | 2026-07-28 |
| ⚠️ | Game Boy / Game Boy Color core | SM83 interpreter, MBC1/2/3/5, scanline PPU with CGB palettes and VRAM banks, timer, joypad, OAM DMA and CGB HDMA, double speed. | `src/Fili.PlaySphere.Emulation.GameBoy/` | **Not validated against hardware test ROMs** (Blargg, mooneye); `GuideLeavesThePlayer` only loads a blank ROM | 2026-07-28 |
| ⚠️ | Open a ROM (`.gb`, `.gbc`) | File picker from the Home hero and the Consoles empty state. | `Services/AppCommands.cs`, `Services/FilePickerService.cs`, `Services/EmulationService.cs` | No test | 2026-07-28 |
| ⚠️ | Player screen | About 59.7 fps `DispatcherTimer` loop, pixel-perfect scaling into a Bgra8888 `WriteableBitmap` (row-by-row `Marshal.Copy`, no unsafe), FPS counter, pause and reset. | `ViewModels/PlayerViewModel.cs`, `Views/PlayerView.axaml(.cs)` | No test of the loop | 2026-07-28 |
| ⚠️ | Input: keyboard and on-screen pad | Arrows, `Z` = B, `X` = A, `Enter` = Start, `Space` = Select, `P` pause, `R` reset; an on-screen touch pad for mobile. | `Views/PlayerView.axaml.cs` | No test; not run on a phone | 2026-07-28 |
| ⚠️ | Battery-backed saves per ROM | `.sav` files next to `config.json` in app-data; fail-soft in the browser. | `Services/BatterySaveStore.cs` | No test | 2026-07-28 |
| ⬜ | Game Boy sound | The APU's registers are stubbed; nothing is synthesised. | `src/Fili.PlaySphere.Emulation.GameBoy/Apu.cs` | | |
| ⬜ | MBC3 real-time clock | Stubbed: reads zero. | `src/Fili.PlaySphere.Emulation.GameBoy/Mbc.cs` | | |

## Downloads, saves, achievements, collections, search

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ⚠️ | Download queue | Active / Queued / Completed / Failed tabs, per-item and global actions. *Simulated:* progress, speed and ETA, 2-slot concurrency and queue promotion from `DownloadService` with no network; storage summary and the Wi-Fi-only toggle are mock values. | `Services/DownloadService.cs`, `ViewModels/DownloadsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Saves | *Simulated:* grouped by game; restore, export, delete; sync states including conflict; a details dialog. Demo data. | `ViewModels/SavesViewModel.cs` | No test (`ASaveSlotIconHoldsThreeToOneOnTheAvatarGround` checks only the icon's contrast) | 2026-07-28 |
| ⚠️ | Achievements dashboard | Completion, rarity, hidden, progress, by console and by game. Demo data. | `ViewModels/AchievementsViewModel.cs`, `ViewModels/GameAchievementsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Collections | Built-in and user-created: create, rename, delete, add and remove games, sorting. In memory only. | `ViewModels/CollectionsViewModel.cs`, `ViewModels/CollectionDetailsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Global search | Across games, store games, consoles, collections and achievements, with recent and suggested searches. | `ViewModels/SearchViewModel.cs` | No test | 2026-07-28 |

## Settings, theming and configuration

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ✅ | Themes: Arcade Dark and high contrast, swapped live | `ThemeManager` swaps the palette dictionary. Both palettes override the `Fili*` tokens of `Fili.MudAvalonia.Theme`, so the theme's controls follow the swap: each colour carries its contrast text, hover, darken and lighten shades (derived as MudBlazor derives them) and, since theme 1.1.0 / 1.2.0, its text and line/glyph colours (`…TextColor` 4.5:1, `…NonTextColor` 3:1). The theme's keyboard focus ring follows the palette: 3px arcade cyan over a dark inner stroke in Arcade Dark, 4px of white in high contrast. | `Services/ThemeManager.cs`, `Styles/Palette.Dark.axaml`, `Styles/Palette.HighContrast.axaml` | `PaletteTokenTests`, `ThemeStateTests` (`TheSelectedOneIsThePrimaryColour`) | 2026-07-28; theme tokens 2026-09-23; text and line colours 2026-12-18 |
| ✅ | The UI is MudBlazor, from `Fili.MudAvalonia.Theme` | The theme (1.2.1 from nuget.org, on Avalonia 12.2.2) draws every control, and the app uses its classes rather than looks of its own: MudText's type ramp (captions and overlines name their colour, text-secondary), MudButton's variants, MudIconButton and MudToggleIconButton, MudFab, MudChip (filters, search terms, static status tags), MudCard and MudPaper, MudAvatar, MudBadge, MudAlert, MudOverlay, MudAppBar, MudSkeleton, MudProgressLinear, MudDivider and the drawer's MudNavMenu. MudBlazor's 4px radius, control sizes and font weights; icons are `PathIcon`s in MudIcon's 24px viewBox sized by the theme's classes. Action labels are uppercase as MudButton's are; buttons that show a value keep their case through `FiliButtonTextTransform`. Hover, focus and press are the theme's state layer; a selected bottom-nav destination or view mode is the theme's `primary`; no app style reaches into a theme template part. The app's own looks are only the dialog paper, the star rating, the clickable card and the on-screen pad. | `Styles/`, `App.axaml`; rules in `.claude/rules/theming.md` | `ThemeAdoptionTests`, `ThemeStateTests`, `ShellDrawerTests` (`AFilterChipKeepsItsCaseWhereAnActionLabelIsUppercase`) | 2026-09-23; theme controls 2026-10-24 |
| ⚠️ | Reduced-motion preference | Sets the theme's `FiliReducedMotion`, which stops the theme's own animations and transitions (ripple, popup fades, skeleton pulse, state-layer fades) except an indeterminate progress indicator's, and detaches the app's own motion (`Styles/Motion.axaml`: the card press scale). | `Services/ThemeManager.cs` | No test | 2026-07-28; theme switch 2026-11-05 |
| ⚠️ | Language selector | *UI only:* there is no localisation. | `ViewModels/SettingsViewModel.cs` | No test | 2026-07-28 |
| ⚠️ | Emulator core list | The real cores and the demo cores. | `ViewModels/SettingsViewModel.cs`, `Services/EmulationService.cs` | No test | 2026-07-28 |
| ⚠️ | Demo content toggle | `LoadDemoContent` in `config.json`; `Debug_DataTest` builds only (hidden in Debug and Release); applies on restart; the app runs empty without it. | `Services/AppConfig.cs`, `ViewModels/SettingsViewModel.cs` | No test | 2026-09-10 |
| ⚠️ | Persisted config file in app-data | Trim-safe source-generated JSON; fail-soft in the browser. | `Services/AppConfig.cs` | No test | 2026-07-28 |

## Build configurations

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ✅ | `Debug` / `Release` | App-data folder `%AppData%\FiliPlaySphere`; **no demo content**: an empty library, real stores and ROMs only. | `Directory.Build.props`, `Services/AppConfig.cs` | `dt.sh build` | 2026-09-10 |
| ⚠️ | `Debug_DataTest` | A Debug-equivalent build (DEBUG/TRACE, no optimisation, DevTools) that isolates **all** persisted data in `%AppData%\FiliPlaySphere.DataTest`: `config.json`, battery saves, store sessions. The only configuration that loads the demo universe. The desktop window title gets a "— Data Test" suffix. Own `bin`/`obj`, so it never overwrites Debug output. `Directory.Build.props` declares `Configurations` for every project and restates the SDK's debug defaults and the `DATATEST` constant (the SDK applies them only to a configuration named exactly `Debug`); anything keyed off `Configuration == 'Debug'` in a csproj must accept `Debug_DataTest` too. | `Directory.Build.props`, `Services/AppConfig.cs`, `src/Fili.PlaySphere.Stores/Auth/TokenStore.cs` | No test; isolation is compile-time (`#if DATATEST`) and a no-op in the browser, which has no persistent filesystem | 2026-09-10 |
| ✅ | Headless UI tests | `tst/Fili.PlaySphere.UnitTests` runs the real `App` without a display: the drawer's mode per width, the active link, activation versus selection, overlays holding focus, the theme's classes and states, the palettes, the gamepad navigator. `dotnet test Fili.PlaySphere.sln`. | `tst/Fili.PlaySphere.UnitTests/` | 105 tests, `dt.sh test` | 2026-09-23 |
| ⚠️ | Headless screenshot mode | `dotnet run --project src/Fili.PlaySphere.Desktop -c Debug_DataTest -- --capture <dir> [--high-contrast] [--width <px>]` renders **every** sidebar section to PNG and exits, with no display, interactive session or input injection (synthetic clicks and `SendKeys` fail in a non-interactive session). Prefer it to `PFS_START_SECTION` for sweeping every screen, especially when diffing the UI across a bump of the theme, which restyles controls without this repo changing. | `src/Fili.PlaySphere.Desktop/Capture.cs` | Used by hand; no test | 2026-09-23 |
| ✅ | .NET 10 SDK line | `global.json` pins `10.0.100` with `rollForward: latestFeature`, so a build takes the newest 10.0.x SDK installed and never SDK 11. | `global.json` | `dt.sh build` (resolves to 10.0.405) | 2026-12-18 |

## Content packs

| | Feature | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ⚠️ | `ILibraryContentSource` | Games, consoles, collections, achievements, saves, downloads, notifications, store games and accounts. | `src/Fili.PlaySphere.Domain/ILibraryContentSource.cs` | No test | 2026-07-28 |
| ⚠️ | Demo universe pack | 22 console games, 6 consoles, 15 store games and more, all fictional, with generated cover art (never external or copyrighted imagery). Loads **only in `Debug_DataTest` builds**, then gated by `config.json`; referenced only from `AppServices`. | `src/Fili.PlaySphere.DemoContent/DemoContentSource.cs` | No test | 2026-07-28; Debug_DataTest only since 2026-09-10 |

## Platform targets

| | Target | What it does | Code | Checked by | Since |
|---|---|---|---|---|---|
| ✅ | Desktop (Windows, macOS, Linux) | net10.0. | `src/Fili.PlaySphere.Desktop/` | Built and run on Windows; not run on macOS or Linux | 2026-07-28 |
| ⚠️ | Browser (WebAssembly) | net10.0-browser; no persistent filesystem. | `src/Fili.PlaySphere.Browser/` | Builds; no recorded run | 2026-07-28 |
| ⚠️ | Android | net10.0-android (API 36). | `src/Fili.PlaySphere.Android/` | Builds; not run on a device | 2026-07-28 |
| ⚠️ | iOS | net10.0-ios. | `src/Fili.PlaySphere.iOS/` | Compiles on Windows; deploying needs a Mac | 2026-07-28 |
