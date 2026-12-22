# What is left in Fili.PlaySphere

What is built is in [built.md](built.md); a row moves there in the change that finishes it.

## Next

Everything here makes the app work for real on this PC; publishing waits at the end (C19). In
progress, in this order:

- Design 01's list in order (D11–D16); its first item, play time, is built. Next is D11's
  per-game check of which store games can start without their store's client.
- The owner pairs once through the Streaming page (below, Needs the owner).

Next candidates after those: translations, the rest (see Shell and the rest), the Domain models'
text, which a Portuguese person now sees in English among Portuguese screens.

## Planned

### Connecting to Sunshine (D1, D5)

PlaySphere's own client, in `Fili.PlaySphere.Streaming` (C17, C20, C21, C24). Frames with loss
repair, decoding with the person's FFmpeg (D10), the stream page and the Streaming page (pairing,
the host's apps, play, resume, quit) are built (built.md); in order from here:

- Input: keyboard, mouse and gamepad over the control channel (Wolf's input docs).
- Opus audio, and its decryption when the host encrypts it.
- Pacing the pictures to the frame rate and measuring the latency through Avalonia's rendering;
  hardware decoding (FFmpeg's D3D11VA or VA-API) if software decoding at 1080p60 is too slow.
- A host on another machine: the spike ran against this PC's own Sunshine over loopback.
- The host's apps with their box art (Sunshine's `appasset`), and more than one paired host.
- Android (MediaCodec) and iOS (VideoToolbox); the browser cannot speak UDP and would need a
  relay server.

### From design 01 (D11–D16)

What [design 01](design/01-ideas-from-mimic.md) proposed and the owner chose, in order (its
first item, play time from real sessions, is built):

2. Starting Epic, Amazon and Steam games directly (D11): first a per-game check of whether a game
   can run without its store's client, built and tested against real installs; the store's tool
   only for the games that need it.
3. Bigscreen mode with two looks to choose from (D12): PlaySphere's own ten-foot design, and
   categories across with games down. Fullscreen, no window frame, usable with no mouse; button
   hints in the connected pad's own glyphs, a live button test in Settings, and Select+Start held
   to open the menu on pads without a Guide button.
4. External emulators (D13): find the ones installed (RetroArch and its cores first, then
   standalone ones), launch a ROM through the right one, link to each one's official download
   page, and list missing BIOS files by name and checksum, never supplying them.
5. ROM folders per console, scanned read-only, with covers fetched on demand from a public
   thumbnail collection (D14).
6. RetroAchievements (D15) with the person's own account, through rcheevos: in the built-in Game
   Boy core and for games run through RetroArch.
7. Save backups after every session, versioned: the built-in core's battery saves and the save
   folders of the emulators found in 4.
8. A guided first run: the welcome dialog's paths ("look through this PC", "my games are in a
   folder", "I want to play a console"), each read-only.
9. A menu over a running game, for the built-in player and the stream page.

### On the streaming host

When PlaySphere itself runs on the machine Sunshine streams from, Sunshine does the capture and
encoding, and it also covers store games, which open their own windows. The host needs a GPU, a
virtual display or dummy HDMI plug, and a desktop that logs in automatically. In order, after
gamepad input (built):

- Bigscreen mode: see design 01, above.
- Return on game exit: track the launched game and bring PlaySphere back to the front when it
  closes. Steam, legendary and nile start the game in a separate process, so each store needs its
  own handling.
- Game Boy audio: the APU is a register stub.
- Linux launching: GOG `.exe` files through Wine or Proton (`umu-launcher`) and the standard Linux
  GOG folders, preferring native builds; a Wine/Proton path for legendary and nile in Settings.
  Prove it on a Linux test machine. A Windows server needs none of this.
- Sunshine sync, the rest (the sync itself is built, D8): emulated games (ROMs), which `--launch`
  cannot start yet, and syncing by itself when the installed games change.

### Gamepad

- A gamepad service for the browser (the Gamepad API) and mobile heads, which stay (D3).

### Stores

- Steam: the full library, not only installed games (needs a Steam Web API key).
- Automated installs through the backends; real games show an explanatory dialog today. With them,
  a default install folder in Settings → Stores (the field there is a placeholder until then).
- Amazon: in-app sign-in (today `nile auth --login` in a terminal).
- Tokens in the OS credential store on macOS (Keychain) and Linux (libsecret); Windows has DPAPI.
  Behind `ISessionProtector`: libsecret can be proven on a Linux test machine, the Keychain needs a
  Mac.

### Emulation

- Timing inside an instruction: step the Game Boy CPU one memory access at a time, with the timer
  and PPU advancing between accesses, so the mooneye timing ROMs that fail today (call, ret, push,
  pop, jp and rst timing, OAM DMA timing, PPU interrupt and mode timing, `ie_push`) pass. Vendor
  each ROM into `TestRoms/mooneye` as it passes. A rework of `Sm83Cpu`, not a fix.
- The 8 Mb MBC1 multicart wiring (mooneye `emulator-only/mbc1/multicart_rom_8Mb`).
- A Game Boy Advance core: ARM hardware, a separate core project, never the Game Boy one.

### Shell and the rest

- Translations, the rest: the text the Domain models build is still English (about 90 strings:
  `GameStore` status, action and hint text, `Game`/`StoreGame` status, playtime, last-played and
  favourite labels, `SaveFile` kind, time and sync text, `DownloadTask` status and time left,
  `Achievement` rarity and masked text, relative times in `AppNotification` and `GameCollection`).
  The templates bind them straight from the models, so this needs a design of its own: the views
  composing the text from the models' facts through the `Localizer`, or row view models. Also
  text copied once into models (a store's backend status, "Local installs", imported games'
  descriptions) keeps the language it was written in, and dates and sizes are formatted with
  fixed patterns.

### Publishing, last (C19)

Only when the app is ready to deploy: signed release builds and installers, an update feed,
store listings and a page for the app. The Android Release build's trimmer bug (below) blocks
the first Android release.

## Open bugs

- The Android Release build stops in the trimmer (`MSB4096`, found 2026-12-22): a
  `Refit.Reflection` `TrimmerRootAssembly` item, from a package's build targets, has no
  `RootMode`. Debug builds and runs (with `EmbedAssembliesIntoApk` to install by hand).

## Waiting on the owner or on hardware

- Gamepad with a physical pad, through Sunshine and Moonlight, and on Linux: needs a pad and a
  Sunshine and Moonlight setup.
- A synced game played through Moonlight: that it starts, that the stream ends when it is closed,
  and what happens to the game when the stream is quit first. Needs the owner's Sunshine login,
  typed into Settings → Streaming, and a Moonlight client.
- GOG sign-in against the live servers: needs the owner's GOG account.
- The iOS app icon and the app itself on iOS (D3): needs a Mac and an iOS device; nothing here
  can run it.
- Android on WSA-Next shows nothing to an agent: its window could not be found or captured, and
  adb input never reaches an app. Looking at the screens and pressing through them needs a person
  at this PC's desktop, or a real device.
- Pairing through the Streaming page: a person types the PIN the page shows into Sunshine's web
  UI. The protocol was proven by the spike's own pairing, and the page's every other step live;
  the PIN step through the page waits for the owner (Streaming, Pair, then Sunshine's PIN page).
