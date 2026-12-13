# Changelog

All notable changes to **Aether** will be documented in this file.

## [0.3.0] - 2026-12-14

### Added & Improved
- **Official Crimson Glass Branding**: Sculpted obsidian-glass `A` logo (`#10090E`, `#550C24`, `#B80F35`, `#FF385C`, `#FFD6DC`) with internal flowing energy, rotating halo, Windows `.ico`/`.png` assets, and cold-launch animated startup experience (`StartupSplashLayer`).
- **Compact Left-Side Settings & Live Previews**: Redesigned Settings as a ~30%-width left-side sliding glass panel keeping the dashboard visible, with Apply/Cancel snapshots, removed the dedicated Keyboard Shortcuts category in favor of universal `Ctrl + Alt + Space`, and added live visual previews for Appearance, Themes, Background, all 15 Media Progress Bars, Animations, Reminders, and Startup.
- **Compact Wellness & Full Overview Customization**: Reduced Hydration & Medicine tiles to compact `Small` size, added `Move to Page`, `Restore 20 Defaults`, and `Clear Page` (allowing a completely custom or empty Overview).
- **Integrated Task Planner & Calendar**: Future-dated task scheduling, `Today` / `Upcoming` / `Overdue` / `All` views, calendar month navigation with task indicators, and click-a-date task creation/sync.
- **Smart Interactive Reminders & Notification Bell**: Floating `FloatingReminderWindow` over active apps (with `Mark Done`, `Snooze`, `Tomorrow`, and optional follow-up prompt after dismissal) + header `🔔` Notification Center.
- **Further Performance**: Debounced Settings SQLite writes (`SaveSettingsDebounced`), `1/4`-res off-thread backdrop capture with interaction priority yield during active scrolling.

## [0.2.0] - 2026-12-14

### Performance
- Removed per-tile `DropShadowEffect` shader passes from `GlassTileStyle` and `SpatialSliderStyle`.
- Moved `LiveCaptureBackdropService` GDI screen capture to a dedicated background thread (`1/3` resolution + frame-drop backpressure) so UI input and scrolling are never blocked.
- Offloaded `SystemMonitorService.Sample()` to `Task.Run`, cached SMTC album artwork by track key, and suspended hidden-page widget subscriptions & WASAPI loopback capture.
- Added `PerformanceDiagnosticsService` (`FPS`, `Avg/P95 frame ms`, `CPU %`, `Memory MB`, `GC` counts) in **Settings > 18. Diagnostics & About**.

### Interface & Navigation
- Removed visible vertical scrollbars by default across the dashboard, Settings, and Widget Library while preserving mouse-wheel, touchpad, and keyboard scrolling.
- Added smooth inertial scrolling (`PageScroller_PreviewMouseWheel`) and 4 configurable scrollbar modes (`Hidden`, `ThinFloating`, `AutoWhileScrolling`, `VisibleAccessible`).

### Wellness (Hydration & Feature 51: Medicine Reminders)
- Replaced basic Water Tracker with **Advanced Hydration Tracker** (`Glasses`, `Sips`, `Bottles`, `100 ml`, `Custom` modes unified in ml, animated drinking glass with bubbles/reflections, completion pop animation, and cumulative gauge).
- Added **Medicine Reminder (Feature 51)** beside Hydration in the top-left of `Overview` with local SQLite schedules, 3D-style capsule/tablet/syrup illustrations, animated completion & Undo, and CSV export.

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
