# What is left in Fili.PlaySphere

What is built is in [built.md](built.md); a row moves there in the change that finishes it.

## Next

Nothing in progress. Everything here makes the app work for real on this PC; publishing waits at
the end (C19). Next candidates:

- The Sunshine client proper (D5): the spike passed (built.md), so a stream a person can watch
  and play, below.
- Translations, the rest (see Shell and the rest): the Domain models' text, which a Portuguese
  person now sees in English among Portuguese screens.
- Bigscreen mode: `--bigscreen` or a setting; fullscreen, no window frame, a larger focus
  highlight, A/B button hints; usable with no mouse.

## Planned

### Connecting to Sunshine (D1, D5)

PlaySphere's own client, in `Fili.PlaySphere.Streaming` (C17, C20, C21, C24). Frames with loss
repair, decoding with the person's FFmpeg (D10) and a page that shows them are built (built.md);
in order from here:

- Pairing with a PIN in the app (today a script pairs), the host's app list with box art,
  launch, resume and quit; the launch opens the stream page, which nothing opens yet.
- Input: keyboard, mouse and gamepad over the control channel (Wolf's input docs).
- Opus audio, and its decryption when the host encrypts it.
- Pacing the pictures to the frame rate and measuring the latency through Avalonia's rendering;
  hardware decoding (FFmpeg's D3D11VA or VA-API) if software decoding at 1080p60 is too slow.
- A host on another machine: the spike ran against this PC's own Sunshine over loopback.
- Android (MediaCodec) and iOS (VideoToolbox); the browser cannot speak UDP and would need a
  relay server.

### On the streaming host

When PlaySphere itself runs on the machine Sunshine streams from, Sunshine does the capture and
encoding, and it also covers store games, which open their own windows. The host needs a GPU, a
virtual display or dummy HDMI plug, and a desktop that logs in automatically. In order, after
gamepad input (built):

- Bigscreen mode: see Next.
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
- Pairing with a Sunshine host: the PIN is entered by a person in Sunshine's web UI (done once
  for the spike on this PC; the pairing is kept).
