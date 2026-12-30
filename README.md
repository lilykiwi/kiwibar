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

## install
Grab `kiwibar-x.y.z-setup.exe` from [Releases](https://github.com/lilykiwi/kiwibar/releases) (no admin needed), or the portable exe if you'd rather not install. Neither needs .NET installed. They aren't code signed, so SmartScreen will warn you: More info, then Run anyway.

## release
Push a version tag and GitHub Actions builds both files and publishes the release:

```powershell
git tag v0.1.0
git push origin v0.1.0
```

To build them yourself (into `artifacts/`), with [Inno Setup 6](https://jrsoftware.org/isinfo.php) for the installer:

```powershell
./installer/build.ps1 -Version 0.1.0
```

## license
[MIT](LICENSE)
