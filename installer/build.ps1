param([string]$Version = "0.0.0")
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $root "artifacts/publish"
# start from an empty publish folder
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish (Join-Path $root "src/KiwiBar") -c Release -r win-x64 --self-contained `
    -p:Version=$Version -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=embedded -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }
Copy-Item (Join-Path $publish "KiwiBar.exe") (Join-Path $root "artifacts/kiwibar-$Version-portable.exe")
$iscc = @(
    (Get-Command iscc -ErrorAction SilentlyContinue).Source
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) { Write-Warning "Inno Setup 6 not found, so no installer."; return }
& $iscc "/DAppVersion=$Version" (Join-Path $PSScriptRoot "kiwibar.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed" }
