# Architecture — PrismOverlay

## Technology Stack
- **Language**: C# 12 / .NET 8 LTS (`net8.0-windows10.0.22621.0`)
- **UI Framework**: WPF on .NET 8 (`UseWPF`) with Win32 DWM Composition (`DwmExtendFrameIntoClientArea`, `DWMWA_SYSTEMBACKDROP_TYPE`, `SetWindowCompositionAttribute` `ACCENT_ENABLE_ACRYLICBLURBEHIND`) — selected after WinUI 3's `MrtCore.PriGen.targets` required Visual Studio `AppxPackage` MSBuild assemblies unavailable in standalone .NET SDK environments, and because WPF provides full per-pixel composition, multi-window floating widgets, and direct DWM Acrylic tint/alpha control.
- **Native Interop**: P/Invoke (`User32`, `Dwmapi`, `Shell32`, `Ole32`, `Kernel32`)
- **Persistence**: SQLite (`Microsoft.Data.Sqlite`) in `%LocalAppData%\PrismOverlay`
- **Architecture**: MVVM + Modular Services + Dependency Injection (`Microsoft.Extensions.DependencyInjection`)

## Project Structure
```
PrismOverlay/
  PrismOverlay.sln
  src/
    PrismOverlay.Core/          # Models, Interfaces, Services, Events, Safe Parsers
    PrismOverlay.Infrastructure/# SQLite DB, Migrations, Repositories, Settings, Backup, Logging
    PrismOverlay.Platform/      # Win32 Interop, Composition/Backdrop, Hotkeys, Tray, Audio, Media, Monitoring, Display
    PrismOverlay.App/           # WinUI 3 App, Views, ViewModels, Controls, Widgets, Themes, Animations
  tests/
    PrismOverlay.Tests/         # xUnit unit & integration tests
```
