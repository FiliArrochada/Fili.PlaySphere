# FiliPlaySphere — Functionality Registry

> **Keep this file current.** Whenever functionality is **added, removed or changed**, update this registry in the same change. It is the single source of truth for what the app can do and how real each capability is.

**Legend:** ✅ real · 🔶 simulated / mock (interface-first, real backend pluggable) · 🚧 partial

Last updated: 2026-07-30 (store cards: icon actions, single status badge, no truncated labels)

---

## Shell & navigation

| Functionality | Status | Notes |
|---|---|---|
| Responsive shell (sidebar / icon rail / bottom nav + "More" sheet) | ✅ | Width classes: compact <720, medium <1160, wide |
| Back-stack navigation, cached top-level sections | ✅ | `NavigationService`; section state survives switching |
| Global search entry (Ctrl+K), Escape to dismiss/back | ✅ | |
| Downloads indicator with pending badge | ✅ | Counts simulated queue items |
| Notifications / activity flyout | 🔶 | In-memory feed; real events (installs, syncs) publish into it |
| Profile | 🔶 | Placeholder dialog, no accounts |
| Directional (XY / gamepad-style) focus navigation | ✅ | Disabled inside the emulator player |
| Overlay dialog system (keyboard/touch/mouse dismissable) | ✅ | Confirm, message, collection edit, select games, download options, save details, welcome |

## Console library (fictional demo universe)

| Functionality | Status | Notes |
|---|---|---|
| Library browsing: grid/list, search, sort | ✅ UI | Data comes from the demo content pack |
| Filters: console, genre, release period, favourites, installed, recently played | ✅ UI | |
| Favourites + automatic Favourites/Recently Played collections | ✅ | In-memory |
| Game details (hero, rating, achievements/saves summaries, screenshots, related, tech info) | ✅ UI | Screenshots are generated placeholder art |
| Personal star rating | ✅ | In-memory |
| Play (fictional games) | 🔶 | Explanatory dialog; real play is via ROMs (see Emulation) |
| Dev-state previews: Loading / Empty / Error / Offline | ✅ | Settings → Developer, rendered on Library screen |
| Dev launch overrides | ✅ | `PFS_START_SECTION=<nav title>` opens straight to a section, `PFS_SKIP_WELCOME=1` skips the welcome overlay — for UI verification/screenshots |

## Consoles

| Functionality | Status | Notes |
|---|---|---|
| Console browser + per-console details (stats, shelves, scoped search/sort) | ✅ UI | |
| Emulator configuration / controller profile summaries | 🔶 | Mock values on demo consoles; real cores listed in Settings |

## Stores (Heroic-style + Steam)

| Functionality | Status | Notes |
|---|---|---|
| Store integrations: Steam, Epic Games Store, GOG, Amazon Games | ✅/🔶 | Real backends when detected; simulated fallback otherwise |
| Backend detection (probed on Stores screen; status shown per store) | ✅ | `FiliPlaySphere.Stores` project |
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
| Store cards use icon actions | ✅ | Sign in / import / refresh / add-folder / sign-out are 40px icon buttons (labels like "Sign in to Epic Games Store" cannot fit a card); each carries a tooltip + `AutomationProperties.Name`. Exactly one status badge per card; long text trims with a tooltip |
| Store settings (auto-sync toggle, install path) | 🔶 | Placeholders |

## Emulation

| Functionality | Status | Notes |
|---|---|---|
| Core abstraction (`IEmulatorCore`): frames, framebuffer, input, battery RAM | ✅ | `FiliPlaySphere.Emulation` |
| Game Boy / Game Boy Color core (SM83, MBC1/2/3/5, scanline PPU, timer, joypad, HDMA, double speed) | ✅ | Not yet validated against hardware test ROMs |
| Game Boy APU (sound) | 🚧 | Registers stubbed, no synthesis |
| MBC3 real-time clock | 🚧 | Stubbed (reads zero) |
| Open ROM via file picker (.gb/.gbc) | ✅ | Home hero + Consoles empty state |
| Player screen: ~59.7 fps loop, pixel-perfect scaling, FPS counter, pause/reset | ✅ | |
| Input: keyboard (arrows/Z/X/Enter/Space, P pause, R reset) + on-screen touch pad | ✅ | |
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
| Themes: arcade dark + high contrast, live swap | ✅ | |
| Reduced-motion preference (detaches all animations) | ✅ | |
| Language selector | 🔶 | UI only, no localisation |
| Emulator core list (real cores + demo cores) | ✅ | |
| Demo content toggle → `config.json` (`LoadDemoContent`) | ✅ | Applies on restart; app runs empty without it |
| Persisted config file in app-data | ✅ | Trim-safe source-generated JSON, fail-soft on browser |

## Content packs

| Functionality | Status | Notes |
|---|---|---|
| `ILibraryContentSource` interface (games, consoles, collections, achievements, saves, downloads, notifications, store games/accounts) | ✅ | `FiliPlaySphere.Domain` |
| Demo universe pack (22 console games, 6 consoles, 15 store games, …) | ✅ | `FiliPlaySphere.DemoContent`, config-gated |

## Platform targets

| Target | Status | Notes |
|---|---|---|
| Desktop (Windows/macOS/Linux) | ✅ | net8.0 |
| Browser (WebAssembly) | ✅ builds | net10.0-browser; no persistent filesystem |
| Android | ✅ builds | net10.0-android (API 36) |
| iOS | ✅ compiles | net10.0-ios; deploy needs a Mac |
