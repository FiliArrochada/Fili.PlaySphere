# Fili.PlaySphere — decisions and questions

Every decision cites the owner's own words, with the date they said them. A recommendation the
owner has not confirmed is a question, never a decision. Numbers run across the whole repo and are
never reused; a decision is superseded, never edited away.

## Decisions

None recorded yet. When the records were gathered (2026-12-18), no owner's words about this app
were found: the repo's docs and commit messages state its rules without quoting anyone, MemPalace
holds only agents' summaries of the work, there is no handoff for it, and the transcripts of the
sessions that built it (2026-07 to 2026-11) are no longer kept. The transcripts still kept (from
2026-11-14) were searched again the same day for the topic of every question and choice below;
none of the owner's own messages or question-dialog answers speaks of this app. The rules the app
follows are therefore listed below as choices made without the owner, for the owner to confirm or
reverse.

Workspace-wide decisions that also bind this repo are in the workspace `AGENTS.md` and are not
repeated here: the publisher `FiliArrochada` and the `com.filiarrochada.*` ids, the all-rights-reserved
licence for apps, dotless published identities and app-data folders (`FiliPlaySphere`), Central
Package Management, the .NET 10 SDK line in `global.json`, and never committing an email address.

## Open questions

| # | Question | Options, and the recommendation | Asked |
|---|---|---|---|
| Q1 | Where is the app going: is "streamed from a headless server" the direction? The workspace inventory records it as the backlog: a server runs Sunshine and PlaySphere, clients connect with Moonlight, and PlaySphere does no capture or encoding. In order: gamepad input (built), bigscreen mode, return on game exit, Game Boy audio, Linux launching, Sunshine sync. It also records as decided against an own streaming server (emulator cores over WebRTC). No owner's words for either were found. | (a) confirm the direction and the order; (b) change the order; (c) another direction. The plan follows (a) until answered. | 2026-11-09 |
| Q2 | The sidebar's Documentation, Community, Report a problem and Support links point at Heroic's pages (`AppLinks`). | (a) give the app its own pages; (b) hide the links until it has them; (c) keep them as they are. Recommended (a) for Support, (b) for the rest. | 2026-09-10 |
| Q3 | Does the app ship on the browser and mobile heads, or is it a desktop (and streamed) app? They build, but nothing has been run on them, they have no gamepad service, and the streaming direction (Q1) needs only the desktop. | (a) keep all four heads and test them; (b) keep them building, untested, until a release needs them; (c) drop them. No recommendation recorded. | 2026-12-18 |
| Q4 | Which languages does the app ship? The workspace pattern gives every app on the theme a translations project, so a language is a class; the UI is English today and its Settings has a language selector that does nothing. | (a) English only for now; (b) English and Portuguese (pt-PT); (c) another set. Recommended (a) to converge, with (b) as its own change if wanted. | 2026-12-22 |

An answered question becomes a decision and its row says `answered by D<n>`.

## Choices made without the owner

Choices an agent made that the owner never voiced, kept so the owner can confirm or reverse them.
No owner's words for any of these were found (see Decisions above).

| # | Choice | Made by, when | Status |
|---|---|---|---|
| C1 | One library in the style of Heroic: installed games from every store and folder imports listed above the console games, and a Heroic-style grouped sidebar (account block, LIBRARY / STORES / MANAGE, one row per storefront, community links, version line). | Store commits (3efe4bf), 2026-07-28; sidebar and library (0ba550f), 2026-09-10 | open |
| C2 | A local operation never reaches a store account: folder add, remove and rescan and backend probing are offline-only, and contacting a signed-in account at launch is opt-in (`AutoSyncStoresOnLaunch`, off by default). | OAuth and folder-import commit (0102869), 2026-07-30 | open |
| C3 | A local game never needs a store connection: local installs and folder imports are imported at startup, listed and launched with no account, CLI or internet, and survive sign-out. | Commit 0102869, 2026-07-30 | open |
| C4 | Store sign-in is the authorization-code flow in the system browser with the code pasted back, as legendary and gogdl do, since Avalonia has no embedded browser; tokens are plain JSON in app-data for now. | Commit 0102869, 2026-07-30 | open; token storage superseded by C12 on Windows |
| C5 | The fictional demo universe is test data: only a `Debug_DataTest` build loads it, with its own app-data folder; `Debug` and `Release` start empty and show real content only. | Commit 0ba550f, 2026-09-10 | open |
| C6 | No external or copyrighted imagery in the repo: placeholder cover art is generated; real store art is downloaded anonymously at run time and cached, on by default (`DownloadCoverArt`). | Initial commit (2c5e917), 2026-07-28; artwork (0ba550f), 2026-09-10 | open |
| C7 | A manual composition root (`AppServices`), no DI container. | Initial commit (2c5e917), 2026-07-28 | open |
| C8 | The UI is drawn by `Fili.MudAvalonia.Theme`'s own controls and classes (MudBlazor), with no app look-alikes; the colour stays the app's Arcade Dark and high-contrast palettes. | Theme adoption (0eef5b4), 2026-09-23; theme controls (2329dbc), 2026-10-24 | open |
| C9 | Gamepads are read through SDL3 on the Desktop head only, and turned into the keys the UI already handles; in the player the face buttons map by position (South = B, East = A) and Guide always leaves the game. | Built 2026-11-09, committed in ca25680, 2026-12-18 | open |
| C10 | A palette colour used as text or as a line is the colour itself where it reaches 4.5:1 (text) or 3:1 (line) on the page, the surface and its tints, otherwise the same hue lightened until it does; Arcade Dark's secondary and tertiary text and the `dark` colour changed. | Theme 1.2.1 move (99f0387), 2026-12-18 | open |
| C11 | The MBC3 clock is kept in the battery save as the 48-byte trailer other Game Boy emulators write after the RAM (live and latched registers, then the Unix time of the save), so a `.sav` moves between emulators; on load the clock runs forward by the wall time that passed, as the cartridge's own battery would have kept it going. | Plan work, 2026-12-22 | open |
| C12 | Store sessions are encrypted on Windows with DPAPI for the current user, with app-specific entropy, in `store-sessions.dat`; an older plain `store-sessions.json` is taken over and deleted, and a file that will not decrypt starts empty (the person signs in again) rather than failing. Other platforms stay plain JSON until their credential stores are wired. | Plan work, 2026-12-22 | open |
| C13 | The mooneye test ROMs the Game Boy core passes are vendored into the test project with their MIT licence (44 ROMs, 1.7 MB) and run on every test run as a regression gate; the multi-megabyte MBC ROMs stay out for size, and Blargg's ROMs stay out because they state no licence. | Plan work, 2026-12-22 | open |
| C14 | Save states are one quick slot per ROM (`F5` / `F8` and two player buttons), `<rom>.state` beside the battery saves. The format is the core's own, versioned and tied to the ROM's SHA-256, with no promise of compatibility with other emulators or across layout versions: a state that does not fit is refused, never half-loaded. | Plan work, 2026-12-22 | open |
| C15 | The UI is translated through a typed contract: `IMessages` split by area, keys `<Area>_<Thing>` named after the screen or dialog (`Shell` for the shell, `Cards` for the shared templates, `Common_` for text two areas share), one class per language. English ships alone until Q4 is answered; the language follows the OS (falling back to English) until Settings picks one, saved as an ISO 639-2 code. Store, product and backend names, game titles, demo data and messages a store backend returns stay as they are. | Translations convergence, 2026-12-22 | open |
| C16 | A change of language reaches the views at once through bindings, and the text a page builds in code when the page is next shown (the page on screen at once): pages are not subscribed to the `Localizer` one by one, so a detail page can never be kept alive by it. Option lists compared by value became (value, label) pairs, so no logic compares translated text. | Translations convergence, 2026-12-22 | open |
