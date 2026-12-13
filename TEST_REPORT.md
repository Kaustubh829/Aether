# Test Report — Aether v0.2.0

## Environment
- OS: Windows 11 (Build 26300, 26H2) x64
- SDK: .NET 8.0.428 (`Microsoft.Data.Sqlite` 8.0.11, `System.Management` 8.0.0)

## Automated Tests Executed & Passed (Release|x64)
- `PrismOverlay.Tests`: **15/15 Passed** (0 Failed, 0 Skipped, Duration: 40 ms)
  - `OverlayConfigTests` (2 tests)
  - `SafeCalculatorTests` (5 tests)
  - `ExpandedFeatureTests` (8 tests): 6 default pages, 20 Overview widgets, top-left `water` & `medicine` placement, 51-feature registry, Password Generator, Unit Converter, Hydration & Medicine settings defaults
- Self-Contained Release Publish (`win-x64`): Succeeded (`0` errors)
- Independent Portable Smoke Test (`Aether-Portable-x64.zip`, SHA-256 `f2fc723b9e65ddf7a6a756352bea0d809c811585d27020dd685542c894c0a995`): Extracted to `%TEMP%\AetherPortableTest` and verified `Running=True`, `HasExited=False`, `Responding=True`.

## Manual Verification Required by User
1. **Performance & Scrollbar**: Scroll vertically on `Overview`, drag sliders, click checkboxes, switch pages with two-finger horizontal touchpad swipe, and verify the visible scrollbar is hidden while scrolling remains smooth. Inspect live FPS/CPU/Memory in **Settings > 18. Diagnostics & About**.
2. **Advanced Hydration Tracker**: Switch between `Glass`, `Sip`, `Bottle`, `100 ml`, and `Custom` modes; verify unified ml total, animated drinking glass, completion pop animation, and Undo.
3. **Medicine Reminder (Feature 51)**: Add a medicine, mark as `Taken` (verify disappearance animation & checkmark), test `Undo`, and test CSV export in **Settings > 9. Productivity**.
4. **Live Blur & Installer**: Verify live background blur over Brave/YouTube and test `Aether-Setup-x64.exe` from GitHub Releases.
