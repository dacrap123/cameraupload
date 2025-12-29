# Photo Card Importer (Windows / WPF / .NET 8)

Desktop app that watches for inserted cards (SD/USB/camera cards), scans for media, and imports to a structured destination folder. After a verified import, it can optionally delete originals.

## Features

- Removable-drive detection via WMI (`Win32_VolumeChangeEvent`) with debounce
- Media scan (recursive; prefers `DCIM` when present)
- Preview window with thumbnails + selection (Select all / Clear)
- Import into `Base\YYYY\YYYY-MM-DD\` with collision-safe naming (`(1)`, `(2)`, …)
- Duplicate handling (optional SHA-256 hashing, only when needed)
- Verification before delete (size-only or size+hash)
- Safe delete (Recycle Bin when available; fallback to normal delete)
- Tray icon + “run at startup” (HKCU Run key)
- Settings persisted as JSON in AppData + timestamped logs

## Build & Run

Prereqs:
- Windows 10/11
- .NET SDK 8.x

From a terminal:

```powershell
cd PhotoCardImporter
dotnet build .\PhotoCardImporter.sln -c Release
dotnet run --project .\PhotoCardImporter\PhotoCardImporter.csproj
```

Visual Studio:
- Open `PhotoCardImporter/PhotoCardImporter.sln`
- Build + Run

## Publish a single-file EXE

Self-contained (recommended for sharing):

```powershell
cd PhotoCardImporter
dotnet publish .\PhotoCardImporter\PhotoCardImporter.csproj -c Release -r win-x64 `
  /p:PublishSingleFile=true /p:SelfContained=true
```

Output:
- `PhotoCardImporter\PhotoCardImporter\bin\Release\net8.0-windows\win-x64\publish\`

## Build an installer (Inno Setup)

1) Install Inno Setup (free): https://jrsoftware.org/isinfo.php  
2) Publish the app (installer packs the publish folder):

```powershell
cd PhotoCardImporter
dotnet publish .\PhotoCardImporter\PhotoCardImporter.csproj -c Release -r win-x64 /p:SelfContained=true
```

3) Build `installer.exe`:

```powershell
cd PhotoCardImporter
iscc .\installer\PhotoCardImporter.iss
```

Output:
- `PhotoCardImporter\dist\PhotoCardImporter-Setup.exe`

Auto-start + desktop icon:
- The installer offers checkboxes for “Run at Windows startup” and “Create a desktop shortcut”.

Custom icon:
- Inno Setup needs a `.ico` file. Save your icon image as `PhotoCardImporter\assets\AppIcon.png`, then run:
  - `powershell -ExecutionPolicy Bypass -File .\tools\make-icon.ps1`
  This generates `PhotoCardImporter\assets\AppIcon.ico`, which the installer uses automatically.

## Settings, Logs, Startup

- Settings: `%APPDATA%\PhotoCardImporter\settings.json`
- Logs: `%APPDATA%\PhotoCardImporter\Logs\YYYY-MM-DD.log`
- Run at startup: toggled in Settings (writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\PhotoCardImporter`)

## Testing without a real SD card

The app will also treat drives that contain a `DCIM` folder as “camera-like”, even if Windows reports them as fixed. You can simulate a “card” using `subst`:

```powershell
mkdir C:\Temp\MockCard\DCIM
subst X: C:\Temp\MockCard
```

Then copy some media files into `C:\Temp\MockCard\DCIM` and wait for detection. To remove:

```powershell
subst X: /d
```

## NuGet Packages

- `System.Management` — WMI event watchers for drive insertion/removal.
