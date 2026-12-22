# What is left in Fili.PlaySphere

What is built is in [built.md](built.md); a row moves there in the change that finishes it.

## Next

Nothing in progress. Next candidates:

- Translations: converge on the workspace pattern as a change of its own (see Shell and the rest);
  it waits on nothing but the language set (Q4), and English alone is enough to start.
- Bigscreen mode (Q1, step 2): `--bigscreen` or a setting; fullscreen, no window frame, a larger
  focus highlight, A/B button hints; usable with no mouse.

## Planned

### Streaming from a headless server (Q1)

The server runs Sunshine and PlaySphere; clients connect with Moonlight. PlaySphere does no
capture or encoding: Sunshine does, and it also covers store games, which open their own windows.
The server needs a GPU, a virtual display or dummy HDMI plug, and a desktop that logs in
automatically. In order, after gamepad input (built):

- Bigscreen mode: see Next.
- Return on game exit: track the launched game and bring PlaySphere back to the front when it
  closes. Steam, legendary and nile start the game in a separate process, so each store needs its
  own handling.
- Game Boy audio: the APU is a register stub.
- Linux launching: GOG `.exe` files through Wine or Proton (`umu-launcher`) and the standard Linux
  GOG folders, preferring native builds; a Wine/Proton path for legendary and nile in Settings.
  Prove it on a Linux test machine. A Windows server needs none of this.
- Sunshine sync: push each installed game into Sunshine's app list through its local API (port
  47990), with cover art and `--launch <gameId>`, so Moonlight shows the library as tiles; also
  `--exit-with-game` and a Settings → Streaming page.

### Gamepad

- A gamepad service for the browser (the Gamepad API) and mobile heads, if they stay (Q3).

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

- Translations, converging on the workspace pattern in one change: a `Fili.PlaySphere.Translations`
  project referencing nothing (a typed `IMessages` split by area, one class per language,
  `LanguageCache`); views bind `{loc:Localize Key}` through a `Localizer` in the UI project and
  switch language live; view models take the translations they are given; the UI language follows
  the OS until the Settings language selector (UI only today) picks one, saved in `config.json`;
  a localization test class failing on an empty string, mismatched format placeholders, a key a
  view binds that `IMessages` lacks, and literal text in a view. About 430 literal strings in 28
  views today, plus the view models', `StoreService`'s and `AppCommands`' messages. Store and
  product names and the demo universe's data stay untranslated. Languages: Q4.
- The sidebar's community and support links point at Heroic's pages (Q2).

## Open bugs

None recorded.

## Waiting on the owner or on hardware

- Gamepad with a physical pad, through Sunshine and Moonlight, and on Linux: needs a pad and a
  Sunshine and Moonlight setup.
- GOG sign-in against the live servers: needs the owner's GOG account.
- The iOS app icon and the app itself on iOS: needs a Mac. Android: needs a device or emulator run.
- Q1 (the streaming direction and its order), Q2 (the sidebar links), Q3 (the browser and mobile
  heads), Q4 (the languages) in [decisions.md](decisions.md).
