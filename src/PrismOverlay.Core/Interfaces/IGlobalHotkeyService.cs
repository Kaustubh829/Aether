namespace PrismOverlay.Core.Interfaces;

/// <summary>
/// Registers and dispatches system-wide global hotkeys.
/// </summary>
public interface IGlobalHotkeyService : IDisposable
{
    string ActiveShortcutLabel { get; }
    bool UsedFallbackShortcut { get; }
    string? ConflictMessage { get; }

    event EventHandler? ToggleOverlayRequested;

    /// <summary>Initializes the hotkey hook on the given window handle and registers the preferred or fallback shortcut.</summary>
    bool Initialize(nint windowHandle, uint preferredModifiers, uint preferredVirtualKey);

    /// <summary>Attempts to update the registered global toggle shortcut.</summary>
    bool TryUpdateShortcut(uint modifiers, uint virtualKey, string displayLabel);
}
