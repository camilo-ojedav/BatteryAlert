# BatteryAlert

`BatteryAlert` is a Windows desktop app (WinForms, .NET 8) that runs in the system tray and shows configurable battery charge alerts.

## What It Does

- Shows a tray icon with the current battery percentage.
- Colors the tray percentage using the same thresholds configured in the Alerts window:
  - Red: below lower threshold.
  - Yellow: from lower threshold up to before upper threshold.
  - Green: upper threshold and above (100% is always green).
- Detects battery and power-source changes using Windows power notifications (`RegisterPowerSettingNotification`).
- Shows a green 100% alert when charge rises to 100 while connected.
- Shows custom alerts for user-defined percentages.

## Main Features

- Tray menu:
  - `Configuraciones`
  - `Alertas`
  - `Salir`

- `Configuraciones` window:
  - Alert font size.
  - Close behavior for 100% alert and other alerts.
  - Alert position (3x3 grid).
  - Target screen selection for alerts.
  - Screen identification helper.
  - Preview buttons for normal alert and 100% alert.
  - Read-only field showing the active state file path.

- `Alertas` window:
  - Enable/disable each percentage rule.
  - Add new rules (sorted automatically).
  - Delete rules (except 100%).
  - Two-point slider to configure red/yellow/green thresholds.
  - Per-rule power context checks (except 100%):
    - `Plug` check: rule triggers on upward crossing while charging/plugged.
    - `Battery` check: rule triggers on downward crossing while on battery.
  - At least one power-context check always remains selected.

## Developer Options (IDE Only)

Visible only when running from IDE with debugger attached:

- `Lanzar alerta del 100%`
- `Comprobar funcionamiento de deteccion de bateria` (TEST 2)
- `Reiniciar configuraciones`
- `Reiniciar alertas` (keeps only the 100% rule)

These options are hidden in normal compiled executable usage.

## Persistence

State is stored in `BatteryAlertState.json` and saved automatically on changes.

- IDE/debug run: project root.
- Compiled executable:
  - First target: `C:\BatteryAlertState.json`
  - Fallbacks (if root `C:\` is not writable):
    - executable folder
    - `%LocalAppData%\BatteryAlert\BatteryAlertState.json`

The active path is shown in `Configuraciones` (`Ruta de guardado`).

Recommended: do not commit local state file to Git.

## Releases

Prebuilt executables (`.exe`) are published in repository **Releases**.

## Development Requirements

- Windows 10/11
- .NET 8 SDK
- Visual Studio 2022 (recommended) with .NET desktop workload

## Run Locally

```powershell
dotnet restore
dotnet run --project .\BatteryAlert.csproj
```

## Build/Publish Standalone `.exe` (No Installer)

```powershell
dotnet publish .\BatteryAlert.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:PublishTrimmed=false /p:DebugType=None /p:DebugSymbols=false
```

Output:

`.\bin\Release\net8.0-windows\win-x64\publish\BatteryAlert.exe`

## Publish Command Customization

You can customize these parts:

- `-c Release`:
  - `Release` for distribution.
  - `Debug` for quick testing.
- `-r win-x64`:
  - `win-x64` (common 64-bit PCs)
  - `win-arm64` (ARM devices)
  - `win-x86` (32-bit)
- `--self-contained true`:
  - `true`: includes .NET runtime (bigger, no runtime install needed).
  - `false`: smaller output, requires .NET runtime on target machine.
- `/p:PublishSingleFile=true`:
  - `true`: single executable.
  - `false`: multiple files.
- `/p:PublishTrimmed=false`:
  - `false` recommended for WinForms safety.
  - `true` can reduce size but may break runtime behavior if untested.

Alternative example (smaller, runtime required on target machine):

```powershell
dotnet publish .\BatteryAlert.csproj -c Release -r win-x64 --self-contained false /p:PublishSingleFile=true
```

