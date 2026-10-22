---
paths:
  - "src/Fili.PlaySphere/Styles/**"
  - "src/Fili.PlaySphere/Views/**/*.axaml"
  - "src/Fili.PlaySphere/App.axaml"
  - "src/Fili.PlaySphere/Services/ThemeManager.cs"
---

# Theming

## Palettes

- Palettes are ResourceDictionaries with identical keys (`Styles/Palette.Dark.axaml`,
  `Styles/Palette.HighContrast.axaml`), swapped at runtime by `ThemeManager`. **Always consume
  themed brushes with `DynamicResource`.**
- **Both palettes carry the same keys.** Add a token to one palette and you must add it to the
  other; the two `Fili*` key sets are expected to be identical.

## Fili.Theme.MudAvalonia

- Control *structure* comes from **Fili.Theme.MudAvalonia**, NuGet package `Fili.MudAvalonia.Theme`
  (the id predates the project's rename; the assembly and every `avares://` path are
  `Fili.Theme.MudAvalonia`), pinned in `Directory.Packages.props`. It replaces `FluentTheme` and
  carries its own forked base, so there is no `Avalonia.Themes.*` reference here.
- **Its control themes are keyed by TYPE:** a plain `<CheckBox>`, `<ComboBox>`, `<ListBox>`,
  `<Expander>` or `<ProgressBar>` is themed with no class and no markup change — so adopting a new
  theme version can change how an untouched screen looks.
- **Structure versus colour:** the theme owns templates, elevation, typography and states; Arcade
  Dark owns every colour. Each palette therefore ends with a block overriding the theme's `Fili*`
  Color tokens. Those overrides live in the palettes rather than `App.axaml` on purpose —
  ThemeManager swaps the whole dictionary, so this is what makes the shared controls follow High
  Contrast instead of silently staying cyan.

## Never name an app style class something the theme already claims

The theme's classes are MudBlazor's vocabulary: `primary`, `secondary`, `outlined`, `text`,
`filled`, `error`, `small`/`medium`/`large`, `rounded`, `dense`, `flat`, `inset`, `middle`,
`vertical`, `underline`, `h1`–`h6`, `subtitle1/2`, `body1/2`, `caption`, `overline`, `surface`,
`elevation0`–`24`, and since 0.2 also `icon`, `chip`, `alert`, `skeleton`, `circle`, `rectangle`,
`light`, `border`, `centered`, `counter` (the theme README has the full list).

A collision does not fail: `Styles/Controls.axaml` comes later and wins for the setters it
declares, while every setter it *does not* declare leaks through from the theme. That is how
headings once became 19px text inside a 72px line box — `TextBlock.h2` set FontSize and
Foreground, and the theme's `h2` supplied `LineHeight` 72 and `LetterSpacing` -0.5.

- App type classes are therefore `display` / `title` / `subtitle` / `heading`, which the theme
  does not define.
- `Button.primary` is the one deliberate exception, where the theme's shape is wanted — and since
  theme 0.2 a colour class is only a colour, so the contained shape is `filled primary`.
- The 0.2 names collided too and were renamed the same way: `Button.icon` → `iconButton`,
  `ToggleButton.chip` → `filterChip`, `Border.skeleton` → `skeletonBlock`. Later ones likewise:
  `Border.badge` → `tag` (0.7's `badge` is MudBadge) and `Button.nav` → `navItem` (0.9's `nav` is
  MudNavMenu).
- `Border.card` is the other deliberate adoption: since 0.7 it is MudCard, and every card here is
  `card outlined` (no elevation, a hairline), with the app's radius, padding and colours on top.
- Switches and checkboxes carry `primary`, because the theme's default became MudBlazor's grey
  `Color.Default`.

## Other style files

- All animations live in `Styles/Motion.axaml`, detached wholesale when reduced-motion is on.
- Icons are hand-drawn `StreamGeometry` resources in `Styles/Icons.axaml` (even-odd fill; no icon package).
- Shared item templates (game card/row, console card, achievement card) live in
  `Styles/CardTemplates.axaml`, merged app-wide; screen-specific templates stay in their view's resources.
