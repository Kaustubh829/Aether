namespace PrismOverlay.Core.Models;

/// <summary>
/// Determines which monitor the overlay opens on.
/// </summary>
public enum MonitorSelectionMode
{
    ActiveWindow,
    MouseCursor,
    Primary,
    SpecificMonitor
}

/// <summary>
/// Describes the current operational status of the live background blur system.
/// </summary>
public enum BackdropStatus
{
    Uninitialized,
    ActiveDesktopAcrylic,
    ActiveAccentFallback,
    TransparencyDisabledInWindows,
    UnsupportedHardware,
    Error
}

/// <summary>
/// Configuration for the live blurred overlay backdrop and transitions.
/// </summary>
public sealed class OverlayAppearanceConfig
{
    /// <summary>Blur intensity factor (0.0 to 1.0). Maps to acrylic luminosity/blur blend.</summary>
    public double BlurIntensity { get; set; } = 0.85;

    /// <summary>Background dimming opacity (0.0 to 0.90).</summary>
    public double DimmingOpacity { get; set; } = 0.10;

    /// <summary>Tint color ARGB hex string (e.g. "#0F172A").</summary>
    public string TintColorHex { get; set; } = "#0F172A";

    /// <summary>Tint opacity (0.0 to 1.0).</summary>
    public double TintOpacity { get; set; } = 0.12;

    /// <summary>Overall backdrop transparency/luminosity (0.0 = most transparent, 1.0 = most opaque).</summary>
    public double LuminosityOpacity { get; set; } = 0.25;

    /// <summary>Opening/closing transition duration in milliseconds (target 180–250ms).</summary>
    public int TransitionDurationMs { get; set; } = 210;

    /// <summary>Respect reduced motion preference.</summary>
    public bool ReducedMotion { get; set; } = false;

    /// <summary>Target monitor selection rule.</summary>
    public MonitorSelectionMode MonitorMode { get; set; } = MonitorSelectionMode.ActiveWindow;

    /// <summary>Preferred monitor device name when <see cref="MonitorMode"/> is <see cref="MonitorSelectionMode.SpecificMonitor"/>.</summary>
    public string? PreferredMonitorDeviceName { get; set; }
}
