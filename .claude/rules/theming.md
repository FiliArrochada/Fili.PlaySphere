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
  (the assembly and every `avares://` path are
  `Fili.Theme.MudAvalonia`), pinned in `Directory.Packages.props` (0.19.0). Before a bump, read
  every row and "Upgrading from …" section of the theme's `docs/versions.md` up to the new version,
  and render the screens before and after (the Desktop head's `--capture` mode). It replaces `FluentTheme` and
  carries its own forked base, so there is no `Avalonia.Themes.*` reference here.
- **Its control themes are keyed by TYPE:** a plain `<CheckBox>`, `<ComboBox>`, `<ListBox>`,
  `<Expander>` or `<ProgressBar>` is themed with no class and no markup change — so adopting a new
  theme version can change how an untouched screen looks.
- **Structure versus colour:** the theme owns templates, elevation, typography and states; Arcade
  Dark owns every colour. Each palette therefore ends with a block overriding the theme's `Fili*`
  Color tokens. Those overrides live in the palettes rather than `App.axaml` on purpose —
  ThemeManager swaps the whole dictionary, so this is what makes the shared controls follow High
  Contrast instead of silently staying cyan.
- **A colour is five tokens.** Every `Fili{Color}Color` a palette overrides comes with its
  `…ContrastTextColor`, `…HoverColor`, `…DarkenColor` and `…LightenColor`, and
  `FiliActionDefaultColor` with `FiliActionDefaultHoverColor`. Left out, a state keeps the
  theme's own value: until theme 0.18 both palettes set the colours alone, and a filled primary
  button turned the theme's purple under the pointer, cyan or yellow at rest. The shades are
  derived as MudBlazor derives them (Hover the colour at 0x0F, Darken and Lighten its HSL
  lightness -/+ 0.075 with MudColor's rounding); the palette comments say how, so recompute all
  three when a colour changes.
- **Drawer links are `FiliDrawerTextColor`.** Since theme 0.17 a nav link inherits the drawer's
  text colour, as `.mud-nav-link` does, so that token (Arcade Dark's muted `#A6A9D4`, dimmer than
  text-primary as MudBlazor's dark drawer is) is the link colour; the active link is primary. The
  More sheet's menu sits outside the drawer and keeps the page's text colour. Change the token,
  never a Foreground on the rows.
- **A labelled button's height is the theme's**: since 0.17 its label sits on MudButton's 1.75
  line, so a button is its vertical padding plus 1.75 × its font size (36.5px with the theme's
  padding; 39-45px with this app's, 45 for `Styles/Controls.axaml`'s 10px). A `MinHeight` below that does
  nothing; a button that must be shorter takes less padding or a smaller font.

## App styles never reach into the theme's template parts

A selector with `/template/` and a `PART_…` name targets something the theme does not publish:
its published surface is its classes, its `Fili*` keys and the controls' public properties, and
a release may rename or redraw a part without notice. It also fights the theme's states rather
than using them. A Button's fill lives on its root and hover, focus and press on a rounded state
layer over it, so a Background set on the template's ContentPresenter laid a square flat fill
over the state layer (or, for a BorderBrush on focus, did nothing at all).

- **One control's states change through the theme's tokens in that control's `Resources`.** The
  parts paint `DynamicResource` keys and a lookup starts at the control, so
  `<SolidColorBrush x:Key="FiliActionDefaultHoverBrush" Color="{DynamicResource Fili…Color}" />`
  (or `FiliRippleOpacity`) in a button's own `Resources`, or in a container holding only such
  buttons, changes that button's hover, focus and press tint alone. Bind the colour with
  `DynamicResource` so High Contrast still swaps it. A style cannot set resources, so the key
  goes on the element: the danger buttons (error tint), the card's accent action (a filled
  primary button's darken) and the player's pads (primary tint, on the pads' Grid).
- **A resting or selected look is the button's public `Background` / `Foreground` /
  `BorderBrush`**, set by a style on the button (`Button.navBottom.selected`,
  `Button.viewmode.active`); the theme's state layer then still shows over it.
- **Focus is the theme's**: the state layer lights on `:focus-visible`, MudBlazor's own cue. The
  app adds no focus style.
- The one place `/template/` belongs is inside a `ControlTheme` the app defines, where the
  template is the app's own (`CardButtonTheme`, nested `^…` selectors).
- A test may read a part to measure, but prefer what is rendered: `ThemeStateTests` reads pixels
  (a square fill shows in a button's corner, the rounded layer does not) and fails on any
  `/template/` selector outside an app ControlTheme.

## Never name an app style class something the theme already claims

The theme's classes are MudBlazor's vocabulary: `primary`, `secondary`, `outlined`, `text`,
`filled`, `error`, `small`/`medium`/`large`, `rounded`, `dense`, `flat`, `inset`, `middle`,
`vertical`, `underline`, `h1`–`h6`, `subtitle1/2`, `body1/2`, `caption`, `overline`, `paper`
(`surface` until 0.12), `elevation0`–`25`, `icon`, `chip`, `alert`, `skeleton`, `circle`,
`rectangle`, `light`, `border`, `centered`, `counter`, `card`, `badge`, `avatar`, `fab`, `nav`,
`toolbar`, `drawer-header`, `overlay`, `button-group`, `start-icon`/`end-icon`,
`indicator-{colour}`, `hide-icon`, `no-arrows`, … — 169 in 0.19; **grep the theme README's
published class list before naming a new app class**.

A collision does not fail: `Styles/Controls.axaml` comes later and wins for the setters it
declares, while every setter it *does not* declare leaks through from the theme. That is how
headings once became 19px text inside a 72px line box — `TextBlock.h2` set FontSize and
Foreground, and the theme's `h2` supplied `LineHeight` 72 and `LetterSpacing` -0.5.

- App type classes are therefore `display` / `title` / `subtitle` / `heading`, which the theme
  does not define.
- `Button.primary` is the one deliberate exception, where the theme's shape is wanted — and since
  theme 0.2 a colour class is only a colour, so the contained shape is `filled primary`.
- The 0.2 names collided too and were renamed the same way: `Border.skeleton` →
  `skeletonBlock`, and `Border.badge` → `tag` (0.7's `badge` is MudBadge). `ToggleButton.chip`
  became `filterChip` then, and went back to the theme's `chip` with theme 0.18 (below).
- Where the theme now draws the thing itself, the app uses it rather than a look-alike: icon-only
  buttons are the theme's `Button.icon` (MudIconButton; `icon small` on cover art), and the
  drawer is a `SplitView` (MudDrawer) of `TreeView.nav` menus (MudNavMenu). The app's own
  `iconButton` and `navItem` classes are gone. Card actions (`cardIcon`) stay the app's: a filled
  square on a card, which MudIconButton is not.
- Filter chips and the Downloads tabs are the theme's MudChip: `ToggleButton Classes="chip
  outlined"` with `Classes.primary="{Binding $self.IsChecked}"` - a MudChipSet with
  Variant.Outlined and SelectedColor.Primary. The old `filterChip` look-alike painted its fills
  on the template's ContentPresenter (square corners round a pill) and took MudToggleItem's
  darken fill on a selected chip's hover.
- `Border.card` is the other deliberate adoption: since 0.7 it is MudCard, and every card here is
  `card outlined` (no elevation, a hairline), with the app's radius, padding and colours on top.
- Switches and checkboxes carry `primary`, because the theme's default became MudBlazor's grey
  `Color.Default`.

## Button labels are uppercase; values keep their case

Since theme 0.10 a button's label is uppercase, as MudButton's is, and since 0.15 that reaches a
`TextBlock` beside an icon in the button's content. Right for an action ("Play a ROM…", "Clear
filters"). A button that shows a **value** instead — a search term, a
button dressed as a search field, the profile name, the version line, a bottom-nav destination —
puts `<x:String x:Key="FiliButtonTextTransform">none</x:String>` in its own `Resources` or the
nearest panel holding only such buttons. A chip needs none: MudChip's label keeps its case, and
`ShellDrawerTests` pins a filter chip doing so.

## Other style files

- All animations live in `Styles/Motion.axaml`, detached wholesale when reduced-motion is on.
- Icons are hand-drawn `StreamGeometry` resources in `Styles/Icons.axaml` (even-odd fill; no icon package).
- Shared item templates (game card/row, console card, achievement card) live in
  `Styles/CardTemplates.axaml`, merged app-wide; screen-specific templates stay in their view's resources.
