using PrismOverlay.Core.Models;

namespace PrismOverlay.Core.Interfaces;

/// <summary>
/// Manages real-time native background blur composition on the overlay window.
/// </summary>
public interface IOverlayBackdropService : IDisposable
{
    BackdropStatus Status { get; }
    string StatusMessage { get; }
    bool IsSupported { get; }

    event EventHandler<BackdropStatus>? StatusChanged;

    /// <summary>Attaches the real-time backdrop controller to the target window.</summary>
    bool Attach(object window, OverlayAppearanceConfig initialConfig);

    /// <summary>Applies updated blur, tint, dimming, and opacity settings in real time.</summary>
    void UpdateAppearance(OverlayAppearanceConfig config);

    /// <summary>Re-evaluates system transparency settings (e.g., when Windows theme settings change).</summary>
    void RefreshSystemSupport();
}
