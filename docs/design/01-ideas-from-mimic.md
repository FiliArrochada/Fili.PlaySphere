# Ideas from mimic, a Windows game launcher

Status: proposal, 2026-12-22; the owner answered its questions the same day (Q10–Q14, now
D12–D16 in [decisions.md](../decisions.md)), and the order below is the plan's.

The owner pointed at [mimic](https://github.com/mimicodedy/Mimic-Launcher) as something PlaySphere
could learn from. This compares the two and proposes what to take, in order.

## What mimic is

A free Windows 10/11 launcher, first published 2026-12-04 and updated weekly since. It brings
PC games, emulated games and fan-made PC ports into one console-style library for a controller.
It is written in C# with its interface in a WebView2 page. Translations: Portuguese, English and
Spanish.

**Licence: none.** The repository has no licence file, so all rights are reserved by default.
Everything here comes from its README, its website and its screenshots; its code was not opened,
and nothing of it may be copied or translated into PlaySphere. Ideas and features can be taken;
an implementation must be PlaySphere's own. Its catalogs ship commercial box art, logos and
artwork. PlaySphere never bundles imagery and stays that way.

What it does, by its own description:

- **Emulation:** pick a console and it recommends, installs from the official source and sets
  up an external emulator. It names DuckStation, PCSX2, RPCS3, Dolphin, Cemu, PPSSPP, melonDS,
  xemu, Xenia, Azahar, Vita3K and RetroArch. It says what is missing (a BIOS), finds emulators
  already installed, and sorts ROMs by console with covers.
- **PC games:** installed games from Steam, Epic and GOG, plus any `.exe`. A catalog of 143,000
  games fills in covers and details. Games from an Epic account come in by themselves, and the
  home screen shows Epic's free games of the week.
- **PC ports and recompilations:** a catalog of 3,800 of them, each with what it needs, a
  step-by-step setup and one-click updates.
- **Living-room UX:**
  - An optional XMB theme: categories across, games down, the game's art as the background,
    sounds.
  - A menu over a running game: Guide, PS or F9. Pads without a Guide button hold Select+Start.
  - A screenshot shortcut. Otherwise the controller belongs to the game.
  - Button glyphs that match the controller, and a live button test.
- **Achievements:** Steam and RetroAchievements in one collection, with a notice drawn inside
  the game. Play time, new games and achievements earn tokens, which buy themes in its own store
  (no real money).
- **Around the games:**
  - A guided first run ("search my whole PC", "my games are in a folder", "I want to play a
    console") that only reads, never moves anything.
  - Saves backed up after every session, with older versions kept.
  - Play time and statistics.
  - Optional sync of its data to the person's Google Drive.
  - A self-updater checked by SHA-256 that rolls back a failed update.
  - A portable zip.

## Side by side

| | mimic | PlaySphere |
|---|---|---|
| Platforms | Windows only | Windows, Linux and macOS desktop; browser, Android and iOS heads (D3) |
| Interface | HTML in WebView2 | Native Avalonia, MudBlazor look; high contrast, reduced motion, screen-reader names |
| Emulation | External emulators it installs and sets up | Its own Game Boy/Color core with save states; other consoles are mock data |
| ROMs | Scanned per console, with covers | Opened one at a time with a file picker |
| Stores | Steam, Epic (account), GOG, any `.exe` | Steam, Epic (legendary and in-app sign-in), GOG (local and sign-in), Amazon (nile), offline folders; local games never need an account (C2) |
| Metadata and art | Big catalogs, art shipped | Store art fetched on demand and cached; generated covers otherwise; nothing bundled |
| Streaming | None | Its own Sunshine client (D5), and this PC's library listed in Sunshine (D8) |
| Living room | XMB theme, overlay menu, glyphs per controller | Gamepad navigation everywhere (SDL3), Guide leaves a game; bigscreen mode is next in plan.md |
| Achievements | Steam and RetroAchievements, real | A dashboard on demo data |
| Saves | Backed up after each session, versioned | Game Boy battery saves real; the Saves screen is simulated |
| Play time | Tracked, with statistics | Shown from Steam only |
| Gamification, cloud account | Tokens, theme store, Google Drive sync | None |
| Updates, packaging | Self-update with rollback, installer and portable zip | Not yet (C19: local first, publishing last) |

What PlaySphere has that mimic lacks:
- runs on more than Windows;
- has a native, accessible interface;
- has built-in emulation that needs no other program;
- covers Amazon and offline folder imports;
- has a strict rule against touching store accounts;
- streams (both ways, through Sunshine).

What mimic has that PlaySphere lacks:
- real external emulators;
- ROM libraries per console;
- real achievements;
- play time;
- save backups;
- a guided first run;
- an overlay over games;
- the living-room polish around the controller.

## Recommended, in order

Each one makes the app more useful on this PC first (C19), smallest and surest first.

1. **Play time and last played, from real sessions.** PlaySphere already watches a launched
   game's process until it ends (the Sunshine sync's `GameProcessWatcher`), so every session it
   starts can be timed. That fills the "last played" and play-time fields that only Steam fills
   today, and gives the home screen a real "continue" row. No owner choice needed.
2. **Bigscreen mode, as planned, with mimic's controller lessons.** Hints at the bottom that show
   the connected pad's own glyphs (Xbox, PlayStation, generic) and a live button test in
   Settings. Holding Select+Start opens the menu on pads without a Guide button. The look is
   PlaySphere's own: mimic's XMB copies a console maker's menu, which an all-rights-reserved app
   should not imitate (Q10). D12 chose both: that design, and a categories-across layout drawn PlaySphere's own way.
3. **External emulators: find, launch, and say what is missing.** Detect the emulators a person
   installed (RetroArch and its cores first, then standalone ones), launch a ROM through the
   right one, and list missing BIOS files by name and checksum, never supplying them.
   Installing an emulator for the person is a step further (Q11; D13: find, launch and link now).
4. **ROM folders per console.** A folder per console is scanned, read-only like the offline
   store folders, so ROMs appear in the library under their console. Covers stay generated
   unless the owner picks an on-demand source (Q12; D14: public thumbnails on demand).
5. **Real achievements.** RetroAchievements for emulated games, signed in with the person's own
   account. rcheevos, its official client library, is MIT-licensed, so it could run inside the
   built-in Game Boy core too. Steam's come from the Steam Web API. Which first is Q13; D15 chose RetroAchievements. The
   dashboard already exists on demo data.
6. **Save backups after every session**, versioned, for the built-in core's battery saves and
   the save folders of the emulators found in 3. This turns the simulated Saves screen real,
   and is local only.
7. **A guided first run.** The welcome dialog grows mimic's three paths ("look through this PC",
   "my games are in a folder", "I want to play a console"), each read-only, reusing the store
   probes and the folder scan.
8. **A menu over a running game**, for the built-in player and the stream page first, where
   PlaySphere draws the picture itself. Over an external fullscreen game it needs a hook into
   that game's rendering, a project of its own; it waits until the rest is done.

Not recommended now (Q14; D16 keeps all of it out):
- the token economy and theme store;
- a Google Drive sync;
- the PC-port and 143,000-game catalogs: curated content with its own data licences, and art
  that would have to be bundled;
- Epic's free-games notice, which contacts a store with no account action asked for;
- Spanish, which D4 leaves out.
