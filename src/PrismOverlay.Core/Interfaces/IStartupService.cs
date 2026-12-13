namespace PrismOverlay.Core.Interfaces;

/// <summary>
/// Manages automatic launch with Windows user login without requiring administrator privileges.
/// </summary>
public interface IStartupService
{
    bool IsStartupEnabled();
    void SetStartupEnabled(bool enabled, bool startMinimizedInTray = true);
}
