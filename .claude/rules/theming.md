---
paths:
  - "src/Fili.PlaySphere/Styles/**"
  - "src/Fili.PlaySphere/Views/**/*.axaml"
  - "src/Fili.PlaySphere/Controls/**/*.axaml"
  - "src/Fili.PlaySphere/App.axaml"
  - "src/Fili.PlaySphere/Services/ThemeManager.cs"
---

# Theming

## The UI is MudBlazor, drawn by the theme

The look comes from the NuGet package `Fili.MudAvalonia.Theme` (assembly and `avares://` paths
`Fili.Theme.MudAvalonia`), pinned in `Directory.Packages.props`, where every Avalonia pin stays at or above the theme's
minimum (raise them together, or restore fails with NU1605). It replaces
`FluentTheme` and carries its own forked base, so there is no `Avalonia.Themes.*` reference here.
Its public surface is its README's class list, `docs/controls.md` and `docs/mudblazor-parity.md`;
write a screen as you would in MudBlazor and use the class the parity doc names.

- **Use the theme's look wherever it has one**, through its classes, never an app copy:
  - text: the type ramp `h1`–`h6`, `subtitle1`/`subtitle2`, `body1`/`body2`, `caption`,
    `overline`, with the theme's sizes and weights (no inline `FontSize`/`FontWeight` on text in
    the ramp); colour classes `primary`, `error`, … and `inherit`; grey supporting text is
    `Foreground="{DynamicResource FiliTextSecondaryBrush}"` (`mud-text-secondary`), dimmer text
    `FiliTextDisabledBrush`. `caption` and `overline` have no colour of their own, as in
    MudBlazor, so every one names its colour - a Foreground or a colour class, usually
    text-secondary - and `ThemeAdoptionTests` fails one that does not;
  - buttons: unclassed (text), `outlined`, `filled` with a colour (`filled primary`,
    `filled error`), `small`/`large`; icon buttons `icon` (`icon filled flat` for a card action);
    a toggled icon is `ToggleButton Classes="icon secondary"` with the two glyphs in a `Panel`
    (MudToggleIconButton), and the button sizes both glyphs; FABs `fab`;
  - a static tag or status is `ContentControl Classes="chip text small {colour}"` (filled,
    `chip small {colour}`, where it sits on cover art); a clickable one is `Button.chip`, a
    filter `ToggleButton Classes="chip outlined"` with `Classes.primary` bound to `IsChecked`;
  - surfaces: `card outlined` (MudCard), `paper outlined` / `paper elevationN` (MudPaper),
    `alert {colour}` (MudAlert: a horizontal `StackPanel` of a bare `PathIcon` and the message;
    the theme gives the icon its 22px, its 12px gap and its first-line place, so no size,
    margin, alignment or `Spacing` here), `overlay dark-background` (MudOverlay), `appbar`;
  - a row that acts, outside a selecting list, is `Button.list-item` (MudListItem with
    `OnClick`); the app has none today - its clickable rows are the app's clickable card;
  - `avatar` for initials or an icon in a circle, `badge` (a `HeaderedContentControl`) for a
    count, `skeleton rectangle` for a placeholder block, `ProgressBar Classes="primary rounded"`;
  - icons are `PathIcon`s, drawn as MudIcon draws them, in a 24px viewBox scaled to the size
    (a glyph keeps its padding; one drawn in another box must be scaled into 24 first): bare is 24px, `small` 20, `large` 36, a colour class colours it; in a
    labelled button, chip or field adornment the icon is `start-icon`/`end-icon` and the host
    sizes, spaces and colours it; in an icon button the button sizes it. No Width/Height on an
    icon a class sizes.
- **The theme's metrics are the app's:** MudBlazor's 4px radius (`FiliCornerRadius`; never an app
  radius on a theme control), its control heights (no `MinHeight`/`Padding` on a theme button,
  field or select, no app touch-target floor), its font weights.
- **Its control themes are keyed by TYPE:** a plain `<CheckBox>`, `<ComboBox>`, `<TextBox>` or
  `<ProgressBar>` is themed with no class — so **never write a blanket style on a type the
  theme templates** (`ThemeAdoptionTests` fails one), and a new theme version can change an
  untouched screen. Before a bump, read the "What changed" and "Upgrading from …" sections of
  each of the theme's version pages (`docs/versions/`) up to the new version, and render the screens before and after (the
  Desktop head's `--capture` mode, with `--high-contrast` and `--width 400` too).
- **Never name an app class something the theme claims** (grep its README's 169-class list
  first): a collision silently mixes the two styles' setters. The look-alikes the app once kept
  (`display`/`title`/`subtitle`/`heading`/`muted`/`faint`, `ghost`/`danger`/`cardIcon`, `panel`,
  `tag`, `sm`/`lg`, `skeletonBlock`, `thin`, `navBottom`, `viewmode`, …) are gone and
  `ThemeAdoptionTests` keeps them gone.

## What stays the app's own

Only what MudBlazor has no component for, in `Styles/Controls.axaml` and the views, drawn with
the theme's tokens:

- `Border.dialog` — the dialogs' paper (MudDialog is a service the theme leaves out): surface,
  `FiliCornerRadius`, elevation 24 and a line for high contrast.
- `Button.star` — the game rating (MudRating is a control of its own).
- `CardButtonTheme` — the clickable card (MudCard has no action area), with the
  action-default state layer; its keyboard focus ring is the theme's, which a control the app
  templates itself takes too.
- `Button.pad` / `padRound` — the on-screen controller's size and shape, on `filled` buttons.
- Layout classes: `settingRow`, `techRow`, `skeletonCard`, `sidebarWide`, the shell's width
  classes.
- Brand art: the palettes' gradients, the logo wordmark, generated cover art and the dark scrims
  that keep icons and initials legible on it.

## Palettes

- Palettes are ResourceDictionaries with identical keys (`Styles/Palette.Dark.axaml`,
  `Styles/Palette.HighContrast.axaml`), swapped at runtime by `ThemeManager`. **Always consume
  themed brushes with `DynamicResource`.** Both carry the same keys: add a token to one, add it to
  the other.
- **A palette is the theme's `Fili*` Color tokens and the brand art, nothing else.** The app uses
  the theme's brushes (`FiliPrimaryBrush`, `FiliTextSecondaryBrush`, `FiliSurfaceBrush`,
  `FiliLinesDefaultBrush`, …) directly; it keeps no brush of its own that repeats one. Its own
  keys are the gradients, `IsHighContrast`, the drawer's store-initials scrim and text
  (`StoreMarkScrimBrush`, `StoreMarkTextBrush`) and a save slot's icon on the default avatar
  ground (`SaveSlotIconBrush`: the primary on Arcade Dark, black on high contrast's near-white
  ground). `PaletteTokenTests` pins them and the focus-ring keys per palette.
- **The keyboard focus ring is the theme's, coloured by the palette:** `FiliFocusRingBrush`,
  `FiliFocusRingInnerBrush` and `FiliFocusRingThickness` - Arcade Dark's 3px cyan over a dark
  inner stroke (it holds 3:1 on the dark surfaces and on light cover art), high contrast's 4px
  of white. They live in the palettes, i.e. the application's resources, because the thickness
  is read by each window's adorner layer.
- The overrides live in the palettes rather than `App.axaml` on purpose: ThemeManager swaps the
  whole dictionary, so the theme's controls follow High Contrast instead of staying cyan. The app
  runs the `Dark` variant under both palettes, so elevation is a shadow in high contrast too; a
  raised surface that must stand off black keeps a line (the top bar, the popover, the dialog).
- **A colour is seven tokens.** Every `Fili{Color}Color` a palette overrides comes with its
  `…ContrastTextColor`, `…HoverColor`, `…DarkenColor` and `…LightenColor`, its
  `…TextColor` (the colour as text, 4.5:1) and `…NonTextColor` (as a line or
  glyph, 3:1) - each the colour itself where it reads, else its hue lightened
  until it does, and `PaletteTokenTests` checks both are the palette's own - and
  `FiliActionDefaultColor` with `FiliActionDefaultHoverColor`; left out, a state keeps the
  theme's own value. The shades are derived as MudBlazor derives them (Hover the colour at 0x0F,
  Darken and Lighten its HSL lightness -/+ 0.075 with MudColor's rounding); the palette comments
  say how, so recompute all three when a colour changes. `FiliOverlayDarkColor`,
  `FiliAvatarTextColor` and `FiliBadgeTextColor` are set too, so scrims, avatars and badges stay
  in the palette; high contrast's avatar text is black, as the theme's own high contrast has it,
  because a plain avatar's ground there is near-white: each palette sets
  `FiliAvatarBackgroundColor`, which the theme paints a default avatar with, to its
  own lines-inputs (`PaletteTokenTests` checks 4.5:1 in both palettes).
- **Drawer links are `FiliDrawerTextColor`**, as `.mud-nav-link` inherits the drawer's text
  colour; the active link is primary. Change the token, never a Foreground on the rows.

## App styles never reach into the theme's template parts

A selector with `/template/` and a `PART_…` name targets something the theme does not publish:
its published surface is its classes, its `Fili*` keys and the controls' public properties, and
a release may rename or redraw a part. It also fights the theme's states: a Background set on a
Button template's ContentPresenter once laid a square flat fill over the rounded state layer.

- A selected or active state is a theme class: a selected bottom-nav destination or library view
  mode is `Classes.primary` bound to it (MudBlazor's `Color.Primary`), not an app fill.
- **Focus is the theme's**: the state layer lights on `:focus-visible`, MudBlazor's own cue.
- The one place `/template/` belongs is inside a `ControlTheme` the app defines, where the
  template is the app's own (`CardButtonTheme`, nested `^…` selectors).
- `ThemeStateTests` reads pixels (a square fill shows in a button's corner, the rounded layer
  does not) and fails on any `/template/` selector outside an app ControlTheme.

## Button labels are uppercase; values keep their case

A button's label is uppercase, as MudButton's is, and that reaches a `TextBlock` beside a
`start-icon`. Right for an action ("Play a ROM…", "Clear filters"). A button that shows a
**value** — a button dressed as a search field, the profile name, the version line, a bottom-nav
destination — puts `<x:String x:Key="FiliButtonTextTransform">none</x:String>` in its own
`Resources` or the nearest panel holding only such buttons. A chip keeps its case on its own
(search terms are clickable chips for that reason), and `ShellDrawerTests` pins it. The app sets
no `FiliButtonTextTransform` globally.

## Other style files

- Reduced motion (`ThemeManager.ApplyReducedMotion`) does two things: it sets the theme's
  `FiliReducedMotion` in the application's resources, which stops every animation and
  transition the theme starts itself (ripple, popup fades, the skeleton pulse, state-layer
  fades) except an indeterminate progress indicator's; and it detaches `Styles/Motion.axaml`,
  the app's own motion, wholesale - today only the clickable card's press scale.
- Icons are hand-drawn `StreamGeometry` resources in `Styles/Icons.axaml` (even-odd fill; no
  icon package), drawn as `PathIcon`s so the theme's icon classes size and colour them. Every
  one is drawn in a 24x24 box, Material's: the theme draws a glyph in that viewBox rather than
  stretching it, so a new glyph drawn in another box must be scaled into 24.
- Shared item templates (game card/row, console card, store card, achievement card) live in
  `Styles/CardTemplates.axaml`, merged app-wide; screen-specific templates stay in their view's
  resources.
