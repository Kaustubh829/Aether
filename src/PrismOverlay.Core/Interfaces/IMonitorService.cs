using PrismOverlay.Core.Models;

namespace PrismOverlay.Core.Interfaces;

/// <summary>
/// Enumerates monitors and resolves which monitor should host the overlay.
/// </summary>
public interface IMonitorService
{
    IReadOnlyList<MonitorInfoModel> GetMonitors();
    MonitorInfoModel GetTargetMonitor(MonitorSelectionMode mode, string? preferredDeviceName = null);
    MonitorInfoModel GetMonitorFromWindow(nint hwnd);
}
