# Changelog

All notable changes to **Aether** will be documented in this file.

## [0.1.0] - 2026-12-14

### Added
- Official rename from temporary project name (`PrismOverlay`) to **Aether** (`Aether.exe`, window titles, system tray, startup registry key, and `%LocalAppData%\Aether\aether_data.db` with automatic migration from legacy `prism_data.db`).
- Real-time GPU-blurred overlay foundation (`WDA_EXCLUDEFROMCAPTURE` + in-memory capture + Gaussian `BlurEffect`), global hotkey (`Alt+Space` / `Ctrl+Alt+Space` fallback), `Escape` focus restoration, and native system tray.
- 6-page spatial dashboard (`Overview` with 20 default widgets, `Productivity`, `Media & Audio`, `System Controls`, `Personal Space`, `Utilities`), `+ Add Widgets` library, `✎ Edit Layout` mode, and floating mini-widget windows.
- 15 animated media progress bar styles synchronized to Windows SMTC playback.
- Windows Core Audio master volume, per-app session mixer, audio output enumeration, and WASAPI loopback FFT visualizer.
- Local SQLite persistence for tasks, notes, water intake, habits, journal, expenses, goals, countdowns, reminders, settings, and layouts.
- Automated unit test suite (`PrismOverlay.Tests`: 13 unit tests covering config, safe calculator, widget registry, password generator, and unit converter).

### Known Limitations (v0.1.0 Baseline)
- **Performance**: Scrolling and rapid UI interactions on the 20-widget Overview page currently experience lag due to per-tile `DropShadowEffect` passes, synchronous UI-thread capture calls, and visible scrollbars (scheduled for immediate optimization in the next update).
- **Protected Content (DRM)**: Windows DWM blacks out DRM-protected video streams during capture.
- **External Monitor Brightness & Thermal Sensors**: Hardware brightness via WMI and ACPI thermal zones depend on display/firmware support and report `Unavailable` when restricted.
- **Per-Tab Browser Volume**: Windows Core Audio exposes audio sessions per process, not per browser tab.
- **Visual Verification**: Full interactive desktop verification across all 50 widgets remains pending manual testing.
