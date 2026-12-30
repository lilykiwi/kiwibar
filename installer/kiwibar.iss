#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
[Setup]
; never change AppId, it's how an update finds the old install
AppId={{9DDAB49D-9EA2-482C-8D68-CBA3A67E0BA1}
AppName=Kiwibar
AppVersion={#AppVersion}
AppPublisher=lilykiwi
AppPublisherURL=https://github.com/lilykiwi/kiwibar
; no LicenseFile on purpose: mit doesn't need anyone to click agree
PrivilegesRequired=lowest
DefaultDirName={autopf}\Kiwibar
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
AppMutex=KiwiBar.SingleInstance
CloseApplications=no
UninstallDisplayIcon={app}\KiwiBar.exe
OutputDir=..\artifacts
OutputBaseFilename=kiwibar-{#AppVersion}-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Messages]
SetupAppRunningError=%1 is running.%n%nQuit it with Ctrl+Alt+Shift+K, then click OK.
UninstallAppRunningError=%1 is running.%n%nQuit it with Ctrl+Alt+Shift+K, then click OK.

[Tasks]
Name: "startup"; Description: "Start Kiwibar when I sign in"; Flags: unchecked

[Files]
Source: "..\artifacts\publish\KiwiBar.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Kiwibar"; Filename: "{app}\KiwiBar.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Kiwibar"; ValueData: """{app}\KiwiBar.exe"""; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\KiwiBar.exe"; Description: "Start Kiwibar now"; Flags: nowait postinstall skipifsilent
