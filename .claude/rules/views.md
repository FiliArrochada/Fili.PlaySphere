---
paths:
  - "src/Fili.PlaySphere/Views/**"
---

# Shell and views

## Responsive shell

- `MainView.axaml.cs` sets `compact` (<720), `medium` (<1160) or `wide` classes from the width;
  XAML styles switch sidebar / rail / bottom-nav.
- Two gotchas those styles depend on:
  - selectors must be `:is(UserControl).compact …` — a bare `UserControl` type selector does not
    match the derived `MainView`;
  - `Border#Sidebar` must get its width from a style — a local `Width=` on the element beats every style.
- Screens use `WrapPanel` grids and horizontal scroll rows rather than fixed layouts.

## Sidebar

- Grouped Heroic-style navigation built in `MainView.axaml` from `MainViewModel`'s
  `LibraryNavItems` / `StoresNavItem` / `StoreLinks` / `ManageNavItems`, all reusing the `NavItems`
  instances so selection and badges stay in sync with the rail and bottom nav.
- Rows come from the shared `SidebarNavItem` / `SidebarStoreItem` templates and invoke
  `AppCommands`, so the same template works inside an `ItemsControl` and a bare `ContentControl`.
- The footer holds About/Quit/version plus a manual collapse toggle (`IsSidebarCollapsed`,
  previewable with `PFS_COLLAPSE_SIDEBAR=1`). The store submenu folds under a chevron
  (`IsStoreListExpanded`).
- The community/support rows after the last separator open `AppLinks` URLs through
  `TopLevel.Launcher` — those constants are placeholders pointing at the reference project (Heroic)
  until Fili.PlaySphere has pages of its own.

## Dialogs

Overlay-based (works on mobile/browser, no native windows). `DialogService.ShowAsync` pushes a
`DialogViewModel<TResult>`; the shell renders `TopDialog` over a scrim. Escape/scrim-tap dismissal
is handled in `MainView` code-behind.
