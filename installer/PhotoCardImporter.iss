; Photo Card Importer - Inno Setup installer script
; Build prereq: publish output must exist at:
;   ..\PhotoCardImporter\bin\Release\net8.0-windows\win-x64\publish\
;
; Build installer (after installing Inno Setup):
;   iscc .\installer\PhotoCardImporter.iss

#define MyAppName "Photo Card Importer"
#define MyAppExeName "PhotoCardImporter.exe"
#define MyAppPublisher "Erik"
#define MyAppURL "https://example.invalid"
#define MyAppVersion "1.0.0"

[Setup]
AppId={{A91D9A0D-1E61-4B9B-97A0-44C76DF4C54E}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=PhotoCardImporter-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
UninstallDisplayIcon={app}\{#MyAppExeName}

; Custom installer icon (generate this from assets\AppIcon.png via tools\make-icon.ps1).
SetupIconFile=..\assets\AppIcon.ico

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: checkedonce
Name: "startup"; Description: "Run at Windows startup (current user)"; GroupDescription: "Startup:"; Flags: checkedonce

[Files]
Source: "..\PhotoCardImporter\bin\Release\net8.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion
Source: "..\assets\AppIcon.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\AppIcon.ico"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\AppIcon.ico"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "PhotoCardImporter"; ValueData: """{app}\{#MyAppExeName}"""; Tasks: startup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
