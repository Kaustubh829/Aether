# Aether (v0.2.0 — Performance & Wellness Update)

> **[Download Aether for Windows 11 (x64)](https://github.com/Kaustubh829/Aether/releases)**

A local-first, native Windows 11 spatial productivity dashboard, media controller, system control center, and customizable widget overlay built with **.NET 8**, **WPF**, **SQLite**, and **Windows native APIs**.

---

## Downloads & Installation

- **Windows Installer (`Aether-Setup-x64.exe`)** — Self-contained per-user installer (no admin or .NET SDK required).
- **Portable Edition (`Aether-Portable-x64.zip`)** — Extract and run `Aether.exe` directly.
- **Checksums (`SHA256SUMS.txt`)** — Verify download integrity via `Get-FileHash`.

See [INSTALLATION.md](INSTALLATION.md) for step-by-step setup, SmartScreen disclosure (unsigned pre-release binaries), and uninstallation instructions.

---

## Currently Implemented Features (v0.1.0)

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
- **Media & Audio**: Windows SMTC metadata/artwork/playback/seek with **15 progress bar styles**, Windows Core Audio master volume & mute (`IAudioEndpointVolume`), per-app audio session mixer (`IAudioSessionManager2`), active output device enumeration, and WASAPI loopback + FFT spectrum visualizer.
- **System & Utilities**: Real CPU, RAM, Battery, Network throughput, WMI Brightness (where supported by hardware), `DriveInfo` Storage Monitor, ACPI/GPU info, Safe Expression Calculator, CSPRNG Password Generator, Unit Converter, Clipboard listener, Open-Meteo Weather, App Launcher, Recent Files, Screen Colour Picker, Screenshot utility, and Power Controls.
- **Local Persistence (SQLite)**: Tasks (circular animated checklist), Quick Notes, Water Tracker, Habits, Daily Journal, Expenses (+ CSV export), Daily Goals, Countdowns, and Reminders stored in `%LocalAppData%\Aether\aether_data.db`.

---

## Keyboard Shortcuts
- **`Alt + Space`** (or **`Ctrl + Alt + Space`** fallback): Toggle Aether overlay
- **`Escape`**: Close active drawer or dismiss overlay and restore focus
- **`Ctrl + K`**: Focus Universal Search / Command Bar
- **`Ctrl + Left` / `Ctrl + Right`**: Switch dashboard pages

## Privacy
- Local-first: no account, no telemetry, no ads, no cloud sync.
- Screen Time tracking is **disabled by default** (opt-in).
- Audio visualizer uses system render loopback (`WASAPI`) without microphone access or audio recording.

## Known Limitations & Roadmap
- See [KNOWN_LIMITATIONS.md](KNOWN_LIMITATIONS.md), [FEATURE_CHECKLIST.md](FEATURE_CHECKLIST.md), and [CHANGELOG.md](CHANGELOG.md).
- **Upcoming (`v0.2.0`)**: Scroll & click performance optimization (removing visible scrollbars, offloading capture/monitoring off UI thread, eliminating per-tile `DropShadowEffect` overhead), redesigned Hydration Tracker, and Medicine Reminder (Feature 51).

## Build From Source
```powershell
dotnet build PrismOverlay.sln -p:Platform=x64 -c Release
dotnet test tests\PrismOverlay.Tests\PrismOverlay.Tests.csproj -p:Platform=x64 -c Release
.\packaging\build-release.ps1 -Version 0.1.0
```
