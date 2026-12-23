# design notes

## how Seelen UI does it (read from its source, partly)
| job | how |
|---|---|
| reserve space | appbar API (`SHAppBarMessage`) |
| hide native taskbar | auto-hide + DLL subclass inside explorer, detaches if Seelen exits |
| tray icons | explorer hook on `Shell_NotifyIcon` traffic |
| pinned apps | read-only registry (`Taskband\FavoritesResolve`), folder fallback |
| menus and popups | webviews (a failed one just loses the feature) |

## how we plan to do it (not built yet)
- appbar API for our bar, same registry read for pins, native menus.
- tray and window list: try the ManagedShell library (used by RetroBar). not added or verified yet.
- fail safe:
  1. save the user's taskbar state before touching it.
  2. a separate watchdog process waits on the bar and checks a heartbeat. on crash, kill or hang it
     removes the bar and restores the taskbar to fully visible.
  3. on startup, restore from a leftover save.
  4. panic hotkey.

## what's built so far
- menu bar (top) and dock (bottom), both app bars, one pair on every display. menus are native.
- the window list is our own `EnumWindows` pass. ManagedShell's task service changes system settings
  (task manager window, minimize behaviour), so it waits until the watchdog exists.
- pins come from the shortcut folder only. the registry read (order, store apps) is still to do.
- the taskbar is hidden while the bar runs: auto-hide (gives the space back) plus `SW_HIDE` on the
  taskbar windows (stops it sliding up), re-applied twice a second. no code in explorer.
- the old auto-hide setting is saved to `%LOCALAPPDATA%\KiwiBar\taskbar-state.txt` first. the file
  only exists while the taskbar is changed, and is never overwritten.
- the watchdog is the same exe with `--watchdog <pid>`. it restores when the bar exits for any reason,
  and kills it first if the UI thread stops beating for 5s. no watchdog, no hiding.
- if the watchdog dies, the bar quits and restores. if both die (or the power goes), the next start
  restores from the save.
- not built: tray icons (they are unreachable while the taskbar is hidden).
- the dock either hides until the mouse touches the bottom edge (reserves no space) or always shows.
- hot corners, picked in kiwi menu > KiwiBar settings, saved to `%APPDATA%\KiwiBar\settings.json`.
- three looks (glass, graphite, frost): one theme file each in `Themes/`, shared shapes in `Styles.xaml`.
