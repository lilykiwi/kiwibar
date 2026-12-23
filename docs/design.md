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
- the native taskbar is not touched. if kiwibar is killed, nothing needs restoring by us.
- not built: tray icons, watchdog, hiding the taskbar.
