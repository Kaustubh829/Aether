# Implementation Plan — PrismOverlay (Temporary Name)

> **Status**: Phase 1 in progress  
> **Target**: Windows 11 (x64), .NET 8 LTS, WinUI 3 + Windows App SDK + Win32 Interop  
> **Project Root**: `C:\Users\Loq\.gemini\antigravity\scratch\PrismOverlay`

---

## Phase 1 — Native Overlay Foundation (Critical Acceptance Gate)
- [x] Environment inspection & .NET 8 SDK setup (downloading)
- [x] WinUI 3 (`Microsoft.WindowsAppSDK`) single-instance desktop application (`PrismOverlay`)
- [x] Real-time live background blur (`DesktopAcrylicController` with `IsInputActive = true` + configurable tint, luminosity/dimming, opacity, and fallback handling)
- [x] Frameless, borderless, full-screen coverage (including taskbar) via `AppWindow` / `OverlappedPresenter` + Win32 `MONITORINFO`
- [x] Multi-monitor support (active window monitor, mouse pointer monitor, primary monitor, or user-selected monitor)
- [x] Global hotkey registration (`RegisterHotKey` with `Alt+Space` preferred, automatic fallback to `Ctrl+Alt+Space` on conflict, configurable)
- [x] `Escape` key dismissal with smooth fade+zoom transition
- [x] Previous-window focus restoration (`GetForegroundWindow` / `SetForegroundWindow` with `AttachThreadInput` fallback)
- [x] Native Windows system tray integration (`Shell_NotifyIconW`)
- [ ] Windows Startup Registration (`HKCU\...\Run`, enabled by default, silent tray start)
- [ ] Phase 1 verification & build

## Supplementary Extensions (Integrated Across Phases 2–8)
- **Automatic Windows Startup**: Silent tray start by default, startup options in General Settings (`StartWithWindows`, `StartMinimizedInTray`, `OpenOnLogin`, `RestoreLastWorkspace`, `RestoreFloatingWidgets`).
- **Interactive Checklist To-Do Design**: Circular completion checkboxes, animated accent fill & drawn checkmark, left-to-right animated strikethrough, opacity fade, sound, move-to-bottom, undo, quick entry, celebration particles.
- **Premium Animations & Micro-Interactions**: Theme-specific animation personalities (Liquid Glass, Fluent Acrylic, Minimal Frosted, Futuristic), 4 intensity presets (`Minimal`, `Balanced`, `Expressive`, `Cinematic`), cursor-following glow, per-widget animations.
- **6-Mode Background System**: `LiveApplicationBlur` (default), `CustomImage`, `AnimatedBackground`, `GradientBackground`, `MusicReactive`, `Hybrid`.
- **17-Section Searchable Settings Center**: In-app glass overlay with live preview, section resets, and global reset.

## Phase 2 — UI Framework and Themes
- Reusable `GlassTile` control & `BentoGrid` layout engine (drag-and-drop, resize, snap-to-grid, layout edit mode, JSON/SQLite persistence)
- Header (clock, date, greeting, universal search trigger, workspace selector, edit/appearance/settings/close buttons) & Bottom Utility Dock
- Four distinct visual themes: Liquid Glass (default), Windows Fluent Acrylic, Minimal Frosted Glass, Futuristic Control Center
- Custom Theme Editor with live preview, custom presets (create/edit/duplicate/delete/import/export/reset), adaptive album/accent colour extraction

## Phase 3 — Productivity Widgets & SQLite
- SQLite database (`Microsoft.Data.Sqlite`) with migrations, parameterized queries, transactions
- Features 1–8: Daily Task Planner, Quick Notes, Calendar (Month/Week/Day), Water Tracker, Pomodoro Timer (timestamp-based for sleep/wake accuracy), Favourite Links, Countdowns, Reminders (Windows native toast notifications)

## Phase 4 — Media and Audio
- Features 9–12 & 25: Now Playing Media Player (Windows SMTC `GlobalSystemMediaTransportControlsSessionManager`), Master Volume (`CoreAudio` `IAudioEndpointVolume`), Per-App Volume Mixer (`IAudioSessionManager2`), Audio Output Switcher, Live Audio Visualizer (WASAPI loopback + FFT)

## Phase 5 — System Monitoring
- Features 13–16: CPU/GPU/RAM Monitor (PDH/DXGI/GlobalMemoryStatusEx), Battery Status (`GetSystemPowerStatus`), Brightness Slider (WMI `WmiMonitorBrightnessMethods` + DDC/CI where supported), Network Speed Monitor (`NetworkInterface` counters)

## Phase 6 — Personal Utilities
- Features 17–19 & 22: Clipboard History (privacy-aware, opt-in persistence), Safe Expression Calculator, Universal Search & Command Palette, Custom Quick Actions

## Phase 7 — Advanced Features
- Features 20, 21, 23, 24, 26: Focus Mode, Custom Workspaces (Personal, Study, Work, Gaming), Mini Floating Mode (synchronized state), Custom Widgets Library, Daily Activity Report

## Phase 8 — Polish, Testing & Distribution
- Backup & Restore (JSON full export/import with validation & confirmation)
- Accessibility, Keyboard Navigation, Performance & Reduced-Motion modes
- Automated Unit & Integration Tests (`xUnit`)
- MSIX / Self-contained x64 distribution, Installer / Portable build, README & User Guide
