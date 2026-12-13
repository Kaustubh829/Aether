using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace PrismOverlay.Platform.Interop;

/// <summary>
/// Safely subclasses a Win32 HWND so multiple services can observe window messages
/// (e.g. WM_HOTKEY, WM_TRAYICON, WM_SETTINGCHANGE) without breaking WinUI 3's WndProc.
/// </summary>
public sealed class WindowSubclassHelper : IDisposable
{
    private readonly nint _hwnd;
    private readonly nint _originalWndProc;
    private readonly NativeMethods.WndProcDelegate _wndProcDelegate;
    private readonly ConcurrentDictionary<int, Func<uint, nint, nint, bool>> _handlers = new();
    private int _nextHandlerId;
    private bool _disposed;

    public WindowSubclassHelper(nint hwnd)
    {
        if (hwnd == 0) throw new ArgumentException("Invalid window handle.", nameof(hwnd));
        _hwnd = hwnd;
        _wndProcDelegate = WndProc;
        nint ptr = Marshal.GetFunctionPointerForDelegate(_wndProcDelegate);
        _originalWndProc = NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWLP_WNDPROC, ptr);
    }

    public int AddHandler(Func<uint, nint, nint, bool> handler)
    {
        int id = Interlocked.Increment(ref _nextHandlerId);
        _handlers[id] = handler;
        return id;
    }

    public void RemoveHandler(int id) => _handlers.TryRemove(id, out _);

    private nint WndProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        foreach (var kv in _handlers)
        {
            if (kv.Value(msg, wParam, lParam))
            {
                return 0;
            }
        }

        return NativeMethods.CallWindowProc(_originalWndProc, hWnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _handlers.Clear();
        if (_originalWndProc != 0 && NativeMethods.IsWindow(_hwnd))
        {
            NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWLP_WNDPROC, _originalWndProc);
        }
    }
}
