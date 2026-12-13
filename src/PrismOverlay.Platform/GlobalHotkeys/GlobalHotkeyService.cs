using PrismOverlay.Core.Interfaces;
using PrismOverlay.Platform.Interop;

namespace PrismOverlay.Platform.GlobalHotkeys;

/// <summary>
/// Registers a system-wide global hotkey via Win32 RegisterHotKey.
/// Attempts the preferred shortcut (Alt+Space) first, falling back to Ctrl+Alt+Space
/// if Alt+Space is already claimed by Windows or another utility (e.g., PowerToys Run).
/// </summary>
public sealed class GlobalHotkeyService : IGlobalHotkeyService
{
    private const int ToggleHotkeyId = 9001;

    private readonly WindowSubclassHelper _subclass;
    private nint _hwnd;
    private int _handlerId;
    private bool _registered;
    private bool _disposed;

    public string ActiveShortcutLabel { get; private set; } = "Unregistered";
    public bool UsedFallbackShortcut { get; private set; }
    public string? ConflictMessage { get; private set; }

    public event EventHandler? ToggleOverlayRequested;

    public GlobalHotkeyService(WindowSubclassHelper subclass)
    {
        _subclass = subclass;
    }

    public bool Initialize(nint windowHandle, uint preferredModifiers, uint preferredVirtualKey)
    {
        _hwnd = windowHandle;
        _handlerId = _subclass.AddHandler(OnWindowMessage);

        if (NativeMethods.RegisterHotKey(_hwnd, ToggleHotkeyId, preferredModifiers | NativeMethods.MOD_NOREPEAT, preferredVirtualKey))
        {
            _registered = true;
            UsedFallbackShortcut = false;
            ConflictMessage = null;
            ActiveShortcutLabel = FormatShortcut(preferredModifiers, preferredVirtualKey);
            return true;
        }

        // Fallback to Ctrl + Alt + Space
        uint fallbackMods = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;
        uint fallbackVk = NativeMethods.VK_SPACE;
        if (NativeMethods.RegisterHotKey(_hwnd, ToggleHotkeyId, fallbackMods | NativeMethods.MOD_NOREPEAT, fallbackVk))
        {
            _registered = true;
            UsedFallbackShortcut = true;
            ConflictMessage = $"{FormatShortcut(preferredModifiers, preferredVirtualKey)} was unavailable (claimed by Windows or another app); using Ctrl + Alt + Space instead.";
            ActiveShortcutLabel = "Ctrl + Alt + Space";
            return true;
        }

        _registered = false;
        ActiveShortcutLabel = "Unavailable";
        ConflictMessage = "Could not register global hotkey (Alt+Space and Ctrl+Alt+Space both conflicted). Use the system tray icon or configure a custom hotkey.";
        return false;
    }

    public bool TryUpdateShortcut(uint modifiers, uint virtualKey, string displayLabel)
    {
        if (_hwnd == 0) return false;

        if (_registered)
        {
            NativeMethods.UnregisterHotKey(_hwnd, ToggleHotkeyId);
            _registered = false;
        }

        if (NativeMethods.RegisterHotKey(_hwnd, ToggleHotkeyId, modifiers | NativeMethods.MOD_NOREPEAT, virtualKey))
        {
            _registered = true;
            UsedFallbackShortcut = false;
            ConflictMessage = null;
            ActiveShortcutLabel = displayLabel;
            return true;
        }

        ConflictMessage = $"Could not register {displayLabel}; it may be in use by another application.";
        return false;
    }

    private bool OnWindowMessage(uint msg, nint wParam, nint lParam)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam == ToggleHotkeyId)
        {
            ToggleOverlayRequested?.Invoke(this, EventArgs.Empty);
            return true;
        }
        return false;
    }

    private static string FormatShortcut(uint mods, uint vk)
    {
        var parts = new List<string>();
        if ((mods & NativeMethods.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((mods & NativeMethods.MOD_ALT) != 0) parts.Add("Alt");
        if ((mods & NativeMethods.MOD_SHIFT) != 0) parts.Add("Shift");
        if ((mods & NativeMethods.MOD_WIN) != 0) parts.Add("Win");
        parts.Add(vk == NativeMethods.VK_SPACE ? "Space" : $"0x{vk:X2}");
        return string.Join(" + ", parts);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_registered && _hwnd != 0)
        {
            NativeMethods.UnregisterHotKey(_hwnd, ToggleHotkeyId);
            _registered = false;
        }
        if (_handlerId != 0)
        {
            _subclass.RemoveHandler(_handlerId);
        }
    }
}
