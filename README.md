# kiwibar 🥝

A tiny native Windows taskbar replacement, built with C# and WPF.

> Early days: right now it only opens a placeholder window. It doesn't touch your taskbar yet.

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
