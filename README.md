# kiwibar 🥝

A tiny native Windows taskbar replacement, built with C# and WPF.

> Early days: it adds a macOS-style menu bar at the top and a dock at the bottom. It leaves your normal taskbar alone.
>
> Press **Ctrl+Alt+Shift+K** to quit.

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
