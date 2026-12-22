---
paths:
  - "src/Fili.PlaySphere.Stores/**"
---

# Fili.PlaySphere.Stores

Real store backends behind `IStoreBackend` (probe/list/launch):

- `SteamBackend` — local client via its own VDF parser + `steam://` launch.
- `LegendaryBackend` / `NileBackend` — read those CLIs' config dirs; launch via the CLI.
- `GogBackend` — `goggame-*.info` scan + direct exe launch.

**Another launcher is always optional unless the store requires it (D9).** A game that can run on
its own is started by its executable, never through its store's launcher: GOG never needs Galaxy,
whose config is only read as a hint to where the games are. Steam games go through the Steam client.

All fail-soft. Constructor overrides pin roots/config dirs for testing — **an override must never
fall back to machine-wide paths.**

## Auth/

- Real OAuth: `IStoreAuthenticator` + `GogAuthenticator`/`EpicAuthenticator` implement the
  authorization-code flow via the system browser, with the user pasting the code back (no WebView
  in Avalonia), using the same public client credentials/endpoints as gogdl/legendary.
- **These live calls are unverified against real servers** — keep that caveat in any docs you touch.
- `TokenStore` persists sessions in app-data through an `ISessionProtector`: DPAPI for the current
  user on Windows (`store-sessions.dat`, taking over an older plain `store-sessions.json`), plain
  JSON elsewhere until the Keychain and libsecret are wired. A file that will not decrypt starts
  empty rather than failing. Tests pass their own folder and protector. Its `AppDataFolderName`
  deliberately duplicates `AppConfig.AppDataFolderName`, since this project must not reference the
  UI project.

## OfflineFolderScanner

Imports games from arbitrary folders: goggame manifest first, else a heuristic exe pick (excludes
uninstallers/installers/redists, prefers name-matching, then shallow+large). Backends implementing
`ISupportsOfflineFolders`/`ISupportsSignIn` (GOG, Epic) are wired to
`AppConfig.{Gog,Epic}OfflineFolders` and launch offline games by exe path.

## Never reach an account from a local operation

- `IStoreBackend.ProbeAsync` is offline-only (no token refresh, no HTTP), and
  `GetGamesAsync(includeAccountLibrary: false)` must not use a stored session. That is why GOG emits
  a `gog:<productId>` cover token instead of calling the API itself.
- `StoreService.RefreshStoreAsync(store, includeAccountLibrary: false)` — used by folder
  add/remove/rescan — also leaves `ConnectionState`/`AccountName`/`IsSignedIn` untouched.
- Contacting an account at launch is gated on `AppConfig.AutoSyncStoresOnLaunch` (default **off**).

## Never require a connection for a local game

- `StoreGame.IsLocal` (folder import or local install) makes a game visible in
  `RebuildVisibleGames` regardless of `ConnectionState`.
- `RefreshStoreAsync` runs for every available backend at startup and only marks OAuth-capable
  stores `Connected` when a session exists (otherwise `HasLocalGames` + "Local games only").
- Sign-out/disconnect drop account-derived entries but keep `IsOffline` ones.
