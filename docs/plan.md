# What is left in Fili.PlaySphere

What is built is in [built.md](built.md); a row moves there in the change that finishes it.

## Next

Nothing in progress. Next candidates, following the streaming backlog until Q1 is answered:

- Check the theme move to 1.2.1 by eye: render every section before and after with the Desktop
  head's `--capture`, also with `--high-contrast` and `--width 400`. Done when the differences are
  looked at and any regression fixed; the 1.1.0 and 1.2.0 changes restyle checkboxes, switches,
  sliders, underlines and fill text everywhere, and only two tests caught them.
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

- Pull `SdlGamepadService`'s stick hysteresis and pad merging into a class that can be tested
  without SDL, and test it.
- A gamepad service for the browser (the Gamepad API) and mobile heads, if they stay (Q3).

### Stores

- Steam: the full library, not only installed games (needs a Steam Web API key).
- Automated installs through the backends; real games show an explanatory dialog today.
- Amazon: in-app sign-in (today `nile auth --login` in a terminal).
- Tokens in the OS credential store (DPAPI, Keychain, libsecret) instead of plain JSON.
- Store settings (install path) are placeholders.

### Emulation

- Validate the Game Boy core against hardware test ROMs (Blargg, mooneye), with tests.
- MBC3 real-time clock (stubbed, reads zero).
- Save states.
- A Game Boy Advance core: ARM hardware, a separate core project, never the Game Boy one.

### Shell and the rest

- Localisation: the language selector is UI only.
- The sidebar's community and support links point at Heroic's pages (Q2).
- Scroll position is not kept across navigation (section state is).
- Remove the unused Avalonia template icons: `Assets/avalonia-logo.ico`, `Assets/Icon.png`,
  the Android head's `Icon.png` (still linked as a drawable in its csproj), `wwwroot/favicon.ico`
  and the two `avalonia_anim.xml` drawables.
- Tests for the parts with none: the store backends (VDF parsing, folder scanning, manifest
  reading on fixture folders), the library and its filters, `DownloadService`, `AppConfig`.

## Open bugs

None recorded.

## Waiting on the owner or on hardware

- Gamepad with a physical pad, through Sunshine and Moonlight, and on Linux: needs a pad and a
  Sunshine and Moonlight setup.
- GOG sign-in against the live servers: needs the owner's GOG account.
- The iOS app icon and the app itself on iOS: needs a Mac. Android: needs a device or emulator run.
- Q1 (the streaming direction and its order), Q2 (the sidebar links), Q3 (the browser and mobile
  heads) in [decisions.md](decisions.md).
