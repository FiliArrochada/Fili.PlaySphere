---
paths:
  - "src/Fili.PlaySphere/Views/**"
---

# Shell and views

## Responsive shell

- `MainView.axaml.cs` sets `compact` (<720), `medium` (<1160) or `wide` classes from the width;
  XAML styles switch the drawer and the bottom nav.
- The drawer is the theme's MudDrawer, `SplitView#Drawer`: `CompactInline` and open on wide, the
  56px mini drawer (closed `CompactInline`, icons only) on medium or when collapsed by hand,
  `Inline` and closed (gone) on compact, where the bottom nav and "More" sheet take over.
- Two gotchas those styles depend on:
  - selectors must be `:is(UserControl).compact …` — a bare `UserControl` type selector does not
    match the derived `MainView`;
  - the drawer's `DisplayMode` and `IsPaneOpen` come from styles only — a local value on the
    element beats every style, and the width classes could no longer change it.
- Screens use `WrapPanel` grids and horizontal scroll rows rather than fixed layouts.

## Sidebar

- Grouped Heroic-style navigation in the drawer's pane, one `TreeView.nav` (MudNavMenu) per group:
  `LibraryNavItems`, the Stores group (`StoreMenu`: "All stores", then one link per store),
  `ManageMenu` (Downloads, Settings, Play a ROM…) and `LinkMenu` (community links, Quit). The
  NavItems are the same instances as the bottom nav's, so selection and badges stay in sync.
- A row's header is a horizontal `StackPanel` of a `start-icon` and a `TextBlock`: the shape the
  theme's mini drawer hides the label in. A store's initials take the icon's place (a small
  rounded MudAvatar on the store's art). The group headings are `overline` text.
  Anything else that must leave in the mini drawer carries `sidebarWide` (on a wrapper if the
  element binds its own `IsVisible`).
- Rows run on a tap, Enter or Space (`MainView.axaml.cs`), never on selection: a TreeView selects
  what an arrow key reaches, and Quit must not run because focus passed over it. After any
  selection change the active link snaps back to the section on screen. `ShellDrawerTests` pins
  both.
- The footer holds the version line plus a manual collapse toggle (`IsSidebarCollapsed`,
  previewable with `PFS_COLLAPSE_SIDEBAR=1`). The store links fold under the Stores group's own
  arrow (`IsStoreListExpanded`).
- The community/support rows open `AppLinks` URLs through `TopLevel.Launcher`, and only the app's
  own pages: a link whose page does not exist yet is null and has no row, never another project's
  page (`TheSidebarLinksOnlyToTheAppsOwnPages`).

## Dialogs

Overlay-based (works on mobile/browser, no native windows). `DialogService.ShowAsync` pushes a
`DialogViewModel<TResult>`; the shell renders `TopDialog` over a scrim (the theme's
`overlay dark-background`; the dialog's paper is the app's `Border.dialog`). Escape/scrim-tap dismissal
is handled in `MainView` code-behind.

## Overlays hold the keyboard

The dialog host, the More sheet and the notifications popover (its transparent scrim takes every
click outside it) are overlays, topmost first in that order. While one is open, `MainView`
code-behind moves focus into it, cycles Tab/Shift+Tab inside it, keeps an arrow key or D-pad press
that its controls leave unhandled inside it (XYFocus would otherwise carry focus out), and on
close returns focus to what had it, or the first focusable control if that is gone.

- A key moves focus as a keyboard move (`Focus(NavigationMethod.Tab | Directional, modifiers)`):
  a bare `Focus()` leaves `:focus-visible` unset, so the theme draws no ring. Focus moved on open
  or close is a Tab move only when the last input was a key.
- What a key can reach is focusable, effectively visible, **effectively enabled** (a button whose
  command cannot run is not) and a tab stop; Tab steps on until a control accepts focus.
- `ShellDrawerTests` pins the ring, the disabled-command skip, arrows in the More sheet and the
  popover's Tab/Escape.
