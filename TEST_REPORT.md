# Test Report — Aether v0.3.0

## Environment
- OS: Windows 11 (Build 26300, 26H2) x64
- SDK: .NET 8.0.428 (`Microsoft.Data.Sqlite` 8.0.11, `System.Management` 8.0.0)

## Automated Tests Executed & Passed (Release|x64)
- `PrismOverlay.Tests`: **15/15 Passed** (0 Failed, 0 Skipped)
- Self-Contained Release Publish (`win-x64`): Succeeded (`0` errors, `0` warnings)

## Manual Verification Required by User
1. **Branding & Startup**: Cold-launch `Aether.exe` to verify the crimson glass `A` startup animation and header/taskbar/EXE icon.
2. **Compact Left-Side Settings & Live Previews**: Open `⚙ Settings`, verify the dashboard remains visible on the right, test `Ctrl + Alt + Space` universal shortcut, and inspect live Appearance, Theme, Background, 15 Progress Bar, and Startup previews.
3. **Integrated Planning & Smart Reminders**: Schedule a task on a future Calendar date, verify it appears in both Calendar and Task Planner, and test a due Reminder popup (`Mark Done`, `Snooze`, `Tomorrow`, `Dismiss Anyway`).
4. **Compact Hydration & Medicine + Performance**: Test smooth scrolling, compact top-left tiles, and Overview customization (`Clear Page`, `+ Add Widgets`, `Restore 20 Defaults`).
