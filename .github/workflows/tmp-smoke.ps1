Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Name M -Namespace W -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y); [DllImport("user32.dll")] public static extern void mouse_event(uint f,uint x,uint y,uint d,System.UIntPtr e);'
Add-Type -Name F -Namespace W -MemberDefinition '[DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(System.IntPtr h, out uint p);'
function Fore { $p=[uint32]0; [W.F]::GetWindowThreadProcessId([W.F]::GetForegroundWindow(),[ref]$p)|Out-Null; (Get-Process -Id $p).ProcessName }
function Click($x,$y) { [W.M]::SetCursorPos($x,$y)|Out-Null; Start-Sleep -Milliseconds 500; [W.M]::mouse_event(2,0,0,0,[UIntPtr]::Zero); [W.M]::mouse_event(4,0,0,0,[UIntPtr]::Zero); Start-Sleep 2 }
Add-Type -Name A -Namespace W -MemberDefinition 'public struct R { public int L,T,Rt,B; } [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint a,uint b,ref R r,uint c); public static string Work(){ R r=new R(); SystemParametersInfo(0x30,0,ref r,0); return r.L+","+r.T+" to "+r.Rt+","+r.B; }'
function Area($label) { Write-Output "::warning::$label work area=$([W.A]::Work())" }
function Shot($name,[int]$x,[int]$y,[int]$w,[int]$h) {
  $b=[System.Windows.Forms.Screen]::PrimaryScreen.Bounds
  $bmp=New-Object System.Drawing.Bitmap $b.Width,$b.Height
  [System.Drawing.Graphics]::FromImage($bmp).CopyFromScreen(0,0,0,0,$bmp.Size)
  $codec=[System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | ? MimeType -eq 'image/jpeg'
  $p=New-Object System.Drawing.Imaging.EncoderParameters 1
  $p.Param[0]=New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality),([long]45)
  if($name -eq 'desktop'){ $out=New-Object System.Drawing.Bitmap 1024,360; $g=[System.Drawing.Graphics]::FromImage($out)
    $g.DrawImage($bmp,(New-Object System.Drawing.Rectangle 0,0,1024,100),(New-Object System.Drawing.Rectangle 0,0,1024,100),'Pixel')
    $g.DrawImage($bmp,(New-Object System.Drawing.Rectangle 0,100,1024,260),(New-Object System.Drawing.Rectangle 0,508,1024,260),'Pixel') }
  else { $out=$bmp.Clone((New-Object System.Drawing.Rectangle $x,$y,$w,$h),$bmp.PixelFormat) }
  $out.Save("$PWD\$name.jpg",$codec,$p)
}
$pins="$env:APPDATA\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"
New-Item -ItemType Directory -Force $pins | Out-Null
$sh=New-Object -ComObject WScript.Shell
foreach($a in @{n='File Explorer';t="$env:WINDIR\explorer.exe"},@{n='Command Prompt';t="$env:WINDIR\System32\cmd.exe"},@{n='Paint';t="$env:WINDIR\System32\mspaint.exe"}){
  if(Test-Path $a.t){ $l=$sh.CreateShortcut("$pins\$($a.n).lnk"); $l.TargetPath=$a.t; $l.Save() } }
Area before
Start-Process notepad; Start-Sleep 3
$kb=Start-Process src/KiwiBar/bin/Release/net10.0-windows/KiwiBar.exe -PassThru
Start-Sleep 8
Write-Output "::warning::alive=$(-not $kb.HasExited)"
Area running
Shot desktop
$r=@("start=$(Fore)")
Click 592 680; $r+="click1=$(Fore) minimized=$([bool]((Get-Process notepad|?{$_.MainWindowHandle}) -eq $null))"
Add-Type -Name I -Namespace W -MemberDefinition '[DllImport("user32.dll")] public static extern bool IsIconic(System.IntPtr h);'
$h=(Get-Process notepad|?{$_.MainWindowHandle -ne 0}|select -First 1).MainWindowHandle
$r+="iconic=$([W.I]::IsIconic($h))"
Click 592 680; $r+="click2=$(Fore) iconic=$([W.I]::IsIconic($h))"
Click 431 680; $r+="explorer-pin=$(Fore)"
Write-Output "::warning::$($r -join '; ')"
$b=[System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
[W.M]::SetCursorPos([int]($b.Width/2), $b.Bottom+40) | Out-Null; Start-Sleep 2
Shot hover 212 560 600 208
[W.M]::SetCursorPos(22,14) | Out-Null; [W.M]::mouse_event(2,0,0,0,[UIntPtr]::Zero); [W.M]::mouse_event(4,0,0,0,[UIntPtr]::Zero); Start-Sleep 2
Shot menu 0 0 420 330
[System.Windows.Forms.SendKeys]::SendWait("{ESC}"); Start-Sleep 1
try { Set-DisplayResolution -Width 1280 -Height 720 -Force | Out-Null; Start-Sleep 6; Area after-resize; Write-Output "::warning::alive-after-resize=$(-not $kb.HasExited)" } catch { Write-Output "::warning::resize failed: $_" }
[System.Windows.Forms.SendKeys]::SendWait("^%+k"); Start-Sleep 3
Write-Output "::warning::exited-by-hotkey=$($kb.HasExited)"
Area after-quit
Get-WinEvent -FilterHashtable @{LogName='Application';ProviderName='.NET Runtime';StartTime=(Get-Date).AddMinutes(-3)} -ErrorAction SilentlyContinue | % { Write-Output "::error::$($_.Message -replace "`r?`n",' | ')" }
Stop-Process -Name KiwiBar -ErrorAction SilentlyContinue
