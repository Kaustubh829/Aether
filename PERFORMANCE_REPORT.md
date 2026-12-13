# Performance Report — Aether v0.2.0

## Bottlenecks Identified in v0.1.0
1. **Per-Tile `DropShadowEffect` Passes**: `GlassTileStyle` applied a software `DropShadowEffect` to every dashboard tile (20+ tiles + header + dock), forcing 22+ shader passes on every scroll frame.
2. **UI-Thread GDI Screen Capture**: `LiveCaptureBackdropService` executed `GetDC(0)` + `StretchBlt` + `GetDIBits` synchronously on the WPF UI thread at 30 FPS (`DispatcherPriority.Render`), competing directly with scroll and click events.
3. **UI-Thread SMTC Artwork Decoding & System Polling**: `DashboardStateService` called `SysMonitor.Sample()` and `Media.GetCurrentMediaAsync()` (re-decoding album art streams) every second on the UI thread.
4. **Leaked Page Subscriptions & Always-On Visualizer**: `WidgetHostFactory` attached anonymous `TickUpdated` / `DataChanged` handlers that were never unsubscribed when switching pages, and `WasapiLoopbackVisualizerService` could remain active on non-visualizer pages.

## Optimizations Implemented in v0.2.0
- **GPU-Composited Glass Borders**: Replaced per-tile `DropShadowEffect` in `LiquidGlassStyles.xaml` with zero-overhead vector gradient borders (`GlassBorderBrush`).
- **Off-Thread Live Backdrop Capture**: Moved `StretchBlt` + `GetDIBits` to a dedicated `BelowNormal` background thread at 1/3 resolution (`640×360` on `1920×1080`), with `Interlocked` backpressure so frames never queue up on the UI thread (`DispatcherPriority.Background`).
- **Background Sampling & Artwork Caching**: Offloaded `SysMonitor.Sample()` to `Task.Run`, cached decoded SMTC album artwork by `Title|Artist|Album`, and suspended capture/sampling/WASAPI loopback when hidden or inactive.
- **Subscription Lifecycle Cleanup**: Added `DisposeActivePageSubscriptions()` on every page rebuild to eliminate dead-widget event leaks.
- **Inertial Vertical Scroll & Hidden Scrollbar**: Replaced visible scrollbars with `CompositionTarget.Rendering` inertial wheel smoothing that unhooks automatically when settled.

## Instrumentation (`PerformanceDiagnosticsService`)
Live metrics are exposed in **Settings > 18. Diagnostics & About** (`CurrentFps`, `AverageFrameMs`, `P95FrameMs`, `ProcessCpuPercent`, `MemoryMb`, `Gen0/1/2` GC counts, and active widget count). Interactive 60 FPS frame-time verification requires manual desktop testing by the user.
