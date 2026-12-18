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

An answered question becomes a decision and its row says `answered by D<n>`.

## Choices made without the owner

Choices an agent made that the owner never voiced, kept so the owner can confirm or reverse them.
No owner's words for any of these were found (see Decisions above).

| # | Choice | Made by, when | Status |
|---|---|---|---|
| C1 | One library in the style of Heroic: installed games from every store and folder imports listed above the console games, and a Heroic-style grouped sidebar (account block, LIBRARY / STORES / MANAGE, one row per storefront, community links, version line). | Store commits (3efe4bf), 2026-07-28; sidebar and library (0ba550f), 2026-09-10 | open |
| C2 | A local operation never reaches a store account: folder add, remove and rescan and backend probing are offline-only, and contacting a signed-in account at launch is opt-in (`AutoSyncStoresOnLaunch`, off by default). | OAuth and folder-import commit (0102869), 2026-07-30 | open |
| C3 | A local game never needs a store connection: local installs and folder imports are imported at startup, listed and launched with no account, CLI or internet, and survive sign-out. | Commit 0102869, 2026-07-30 | open |
| C4 | Store sign-in is the authorization-code flow in the system browser with the code pasted back, as legendary and gogdl do, since Avalonia has no embedded browser; tokens are plain JSON in app-data for now. | Commit 0102869, 2026-07-30 | open |
| C5 | The fictional demo universe is test data: only a `Debug_DataTest` build loads it, with its own app-data folder; `Debug` and `Release` start empty and show real content only. | Commit 0ba550f, 2026-09-10 | open |
| C6 | No external or copyrighted imagery in the repo: placeholder cover art is generated; real store art is downloaded anonymously at run time and cached, on by default (`DownloadCoverArt`). | Initial commit (2c5e917), 2026-07-28; artwork (0ba550f), 2026-09-10 | open |
| C7 | A manual composition root (`AppServices`), no DI container. | Initial commit (2c5e917), 2026-07-28 | open |
| C8 | The UI is drawn by `Fili.MudAvalonia.Theme`'s own controls and classes (MudBlazor), with no app look-alikes; the colour stays the app's Arcade Dark and high-contrast palettes. | Theme adoption (0eef5b4), 2026-09-23; theme controls (2329dbc), 2026-10-24 | open |
| C9 | Gamepads are read through SDL3 on the Desktop head only, and turned into the keys the UI already handles; in the player the face buttons map by position (South = B, East = A) and Guide always leaves the game. | Built 2026-11-09, committed in ca25680, 2026-12-18 | open |
| C10 | A palette colour used as text or as a line is the colour itself where it reaches 4.5:1 (text) or 3:1 (line) on the page, the surface and its tints, otherwise the same hue lightened until it does; Arcade Dark's secondary and tertiary text and the `dark` colour changed. | Theme 1.2.1 move (99f0387), 2026-12-18 | open |
