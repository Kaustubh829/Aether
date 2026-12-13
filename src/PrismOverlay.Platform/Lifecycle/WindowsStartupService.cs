using Microsoft.Win32;
using PrismOverlay.Core.Interfaces;

namespace PrismOverlay.Platform.Lifecycle;

/// <summary>
/// Registers or removes PrismOverlay in HKCU\Software\Microsoft\Windows\CurrentVersion\Run.
/// </summary>
public sealed class WindowsStartupService : IStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppValueName = "Aether";
    private const string LegacyValueName = "PrismOverlay";

    public bool IsStartupEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(AppValueName) is string val && !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public void SetStartupEnabled(bool enabled, bool startMinimizedInTray = true)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                        ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

        key.DeleteValue(LegacyValueName, throwOnMissingValue: false);

        if (enabled)
        {
            string? exePath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(exePath))
            {
                string command = startMinimizedInTray ? $"\"{exePath}\" --tray" : $"\"{exePath}\"";
                key.SetValue(AppValueName, command, RegistryValueKind.String);
            }
        }
        else
        {
            key.DeleteValue(AppValueName, throwOnMissingValue: false);
        }
    }
}
