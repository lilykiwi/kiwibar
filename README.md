# kiwibar 🥝

A tiny native Windows taskbar replacement, built with C# and WPF.

> Early days: it adds a macOS-style menu bar at the top and a dock at the bottom. While it runs it hides your normal taskbar, and puts it back when it quits.
>
> Press **Ctrl+Alt+Shift+K** to quit.
>
> Taskbar still missing? Run kiwibar once more and quit it: it restores from its saved state on start.

## goals
- no webviews, real Windows right-click menus
- if it crashes or hangs, your normal taskbar comes back

The plan is in [docs/design.md](docs/design.md).

## run
Needs the .NET 10 SDK.

```powershell
dotnet run --project src/KiwiBar
```

## license
[MIT](LICENSE)
