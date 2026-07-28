# PlayFiliSphere — Functionality Registry

> **Keep this file current.** Whenever functionality is **added, removed or changed**, update this registry in the same change. It is the single source of truth for what the app can do and how real each capability is.

**Legend:** ✅ real · 🔶 simulated / mock (interface-first, real backend pluggable) · 🚧 partial

Last updated: 2026-07-28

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

## Consoles

| Functionality | Status | Notes |
|---|---|---|
| Console browser + per-console details (stats, shelves, scoped search/sort) | ✅ UI | |
| Emulator configuration / controller profile summaries | 🔶 | Mock values on demo consoles; real cores listed in Settings |

## Stores (Heroic-style + Steam)

| Functionality | Status | Notes |
|---|---|---|
| Store integrations: Steam, Epic Games Store, GOG, Amazon Games | 🔶 | Canonical stores exist regardless of demo content |
| Named backends per store (steam-client, legendary, gogdl, nile) | 🔶 | Surface mirrors Heroic's CLI-driven design for later wiring |
| Connect / disconnect accounts | 🔶 | Simulated OAuth delay; disconnect confirm; entitlements hidden while disconnected |
| Library sync per store | 🔶 | Simulated delay + "last synced" tracking + notification |
| Store entitlements list per store (search, sort, filters: installed/favourites) | ✅ UI | Demo entitlements from content pack |
| Install / cancel / uninstall store games | 🔶 | Simulated progress timer + completion notification |
| Launch installed store games | 🔶 | Marks played, explanatory dialog names the backend |
| Store game details page (actions, progress, tech info incl. DRM status, more-from-store) | ✅ UI | |
| Stores section dashboard (connection stats, store cards) | ✅ UI | Also surfaced on Home ("Your stores") and in global search |
| Store settings (auto-sync toggle, install path) | 🔶 | Placeholders |

## Emulation

| Functionality | Status | Notes |
|---|---|---|
| Core abstraction (`IEmulatorCore`): frames, framebuffer, input, battery RAM | ✅ | `PlayFiliSphere.Emulation` |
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
| `ILibraryContentSource` interface (games, consoles, collections, achievements, saves, downloads, notifications, store games/accounts) | ✅ | `PlayFiliSphere.Domain` |
| Demo universe pack (22 console games, 6 consoles, 15 store games, …) | ✅ | `PlayFiliSphere.DemoContent`, config-gated |

## Platform targets

| Target | Status | Notes |
|---|---|---|
| Desktop (Windows/macOS/Linux) | ✅ | net8.0 |
| Browser (WebAssembly) | ✅ builds | net10.0-browser; no persistent filesystem |
| Android | ✅ builds | net10.0-android (API 36) |
| iOS | ✅ compiles | net10.0-ios; deploy needs a Mac |
