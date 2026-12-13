# Known Limitations — PrismOverlay

1. **Protected Content (DRM)**: Windows DWM composition hides or blacks out DRM-protected video streams (e.g., Netflix/Prime Video in Edge with PlayReady) behind translucent overlays by OS security design.
2. **Exclusive Fullscreen Applications**: Games running in legacy Exclusive Fullscreen (not Borderless Windowed) may minimize or obscure overlays when focus changes.
3. **Windows Transparency Effects Disabled**: If the user disables *Transparency effects* in Windows Settings (`Personalization > Colors`), `DesktopAcrylicController` falls back to a tinted solid/fallback surface as dictated by Windows. The app detects this and notifies the user.
4. **Per-Tab Browser Volume**: Windows Core Audio exposes audio sessions per process (e.g., `msedge.exe`, `chrome.exe`), not per individual browser tab.
5. **External Monitor Brightness**: Hardware brightness control via DDC/CI depends on monitor firmware and GPU driver support; unsupported displays clearly indicate hardware unavailability.
6. **Reminders When Terminated**: Local reminders fire when the application is running (including minimized to system tray). Missed reminders during shutdown/sleep are surfaced upon next launch.
