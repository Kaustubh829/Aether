namespace PrismOverlay.Core.Interfaces;

/// <summary>
/// Manages the native Windows system tray icon and context menu.
/// </summary>
public interface ISystemTrayService : IDisposable
{
    event EventHandler? OpenDashboardRequested;
    event EventHandler? HideDashboardRequested;
    event EventHandler? ExitRequested;

    void Initialize(nint windowHandle, string tooltip);
    void UpdateTooltip(string tooltip);
}
