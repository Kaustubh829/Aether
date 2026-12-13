# Aether (v0.1.0)

A local-first, native Windows 11 spatial productivity dashboard, media controller, system control center, and customizable widget overlay built with **.NET 8**, **WPF**, **SQLite**, and **Windows native APIs**.

## Currently Implemented Functionality (v0.1.0 Baseline)

### Core Overlay & Window Management
- **Real-Time Live Blurred Background**: In-memory desktop capture (`SetWindowDisplayAffinity` with `WDA_EXCLUDEFROMCAPTURE` to prevent recursive capture) paired with WPF Gaussian `BlurEffect`, adjustable blur radius, dimming, and tint. Pauses capture when hidden and writes no screenshots to disk.
- **Global Hotkey & Dismissal**: `Alt + Space` (with automatic `Ctrl + Alt + Space` fallback on conflict), `Escape` dismissal, and previous-window focus restoration.
- **System Tray & Windows Startup**: Native `Shell_NotifyIconW` tray menu (`Open`, `Hide`, `Exit Aether`), single-instance enforcement, and `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` silent `--tray` startup registration.
- **Multi-Monitor Support**: Targets the active window monitor, mouse cursor monitor, primary monitor, or a preferred monitor.

### Dashboard, Themes & Customization
- **6 Dashboard Pages**: `Overview` (20 default widget tiles), `Productivity`, `Media & Audio`, `System Controls`, `Personal Space`, and `Utilities`, navigable via page pills, `Ctrl + Left/Right`, or horizontal two-finger touchpad scroll (`WM_MOUSEHWHEEL`).
- **Widget Management**: `+ Add Widgets` searchable catalog, `✎ Edit Layout` mode (reorder, resize, remove without deleting underlying data), right-click context menu, and detachable **Floating Widget Windows**.
- **4 Visual Themes & Custom Backgrounds**: `LiquidGlass`, `FluentAcrylic`, `MinimalFrosted`, and `Futuristic`, custom theme presets, plus `LiveApplicationBlur`, `CustomImage`, `GradientBackground`, and `Hybrid` background modes.
- **Settings Center**: Searchable 18-category settings overlay with `Basic` / `Advanced` / `Expert` complexity modes and JSON backup/restore.

### Media, System & Productivity Integrations
- **Media & Audio**: Windows SMTC (`GlobalSystemMediaTransportControlsSessionManager`) metadata/artwork/playback/seek with **15 progress bar styles**, Windows Core Audio master volume & mute (`IAudioEndpointVolume`), per-app audio session mixer (`IAudioSessionManager2`), active output device enumeration, and WASAPI loopback + FFT spectrum visualizer.
- **System & Utilities**: Real CPU (`GetSystemTimes`), RAM (`GlobalMemoryStatusEx`), Battery (`GetSystemPowerStatus`), Network throughput (`NetworkInterface`), WMI Brightness (where supported by hardware), `DriveInfo` Storage Monitor, ACPI/GPU info, Safe Expression Calculator, CSPRNG Password Generator, Unit Converter, Clipboard listener, Open-Meteo Weather, App Launcher, Recent Files, Screen Colour Picker, Screenshot utility, and Power Controls.
- **Local Persistence (SQLite)**: Tasks (circular animated checklist), Quick Notes, Water Tracker, Habits, Daily Journal, Expenses (+ CSV export), Daily Goals, Countdowns, and Reminders stored in `%LocalAppData%\Aether\aether_data.db` (automatically migrating any existing `PrismOverlay` database).

## Requirements
- Windows 11 (x64)
- .NET 8.0 SDK / Windows Desktop Runtime (`net8.0-windows10.0.22621.0`)

## Build & Run Tests
```powershell
dotnet build PrismOverlay.sln -p:Platform=x64 -c Debug
dotnet test tests\PrismOverlay.Tests\PrismOverlay.Tests.csproj -p:Platform=x64
```

## Known Limitations
See [KNOWN_LIMITATIONS.md](KNOWN_LIMITATIONS.md) and [CHANGELOG.md](CHANGELOG.md).
