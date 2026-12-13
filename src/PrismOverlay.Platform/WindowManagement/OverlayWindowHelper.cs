using System.Windows;
using System.Windows.Interop;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Interop;

namespace PrismOverlay.Platform.WindowManagement;

/// <summary>
/// Configures a WPF <see cref="Window"/> as a frameless, borderless, full-screen overlay
/// covering the taskbar, and handles reliable focus capture & restoration.
/// </summary>
public sealed class OverlayWindowHelper
{
    private readonly Window _window;
    private readonly nint _hwnd;
    private nint _previousForegroundHwnd;

    public nint Hwnd => _hwnd;
    public nint PreviousForegroundHwnd => _previousForegroundHwnd;

    public OverlayWindowHelper(Window window)
    {
        _window = window;
        _hwnd = new WindowInteropHelper(window).EnsureHandle();
        ConfigureAsOverlay();
    }

    private void ConfigureAsOverlay()
    {
        // Keep standard taskbar presence while removing system border/titlebar via WindowStyle="None"
    }

    public void CapturePreviousForegroundWindow()
    {
        nint fg = NativeMethods.GetForegroundWindow();
        if (fg != 0 && fg != _hwnd && NativeMethods.IsWindow(fg))
        {
            _previousForegroundHwnd = fg;
        }
    }

    public void ShowOnMonitor(MonitorInfoModel monitor)
    {
        double scale = monitor.ScaleFactor > 0 ? monitor.ScaleFactor : 1.0;
        _window.WindowStartupLocation = WindowStartupLocation.Manual;
        _window.Left = monitor.X / scale;
        _window.Top = monitor.Y / scale;
        _window.Width = monitor.Width / scale;
        _window.Height = monitor.Height / scale;

        if (!_window.IsVisible)
        {
            _window.Show();
        }

        // Ensure exact physical pixel bounds
        NativeMethods.SetWindowPos(
            _hwnd,
            0,
            monitor.X,
            monitor.Y,
            monitor.Width,
            monitor.Height,
            NativeMethods.SWP_NOZORDER | NativeMethods.SWP_SHOWWINDOW);

        ForceForeground(_hwnd);
    }

    public void HideAndRestoreFocus()
    {
        if (_window.IsVisible)
        {
            _window.Hide();
        }

        if (_previousForegroundHwnd != 0 &&
            _previousForegroundHwnd != _hwnd &&
            NativeMethods.IsWindow(_previousForegroundHwnd) &&
            NativeMethods.IsWindowVisible(_previousForegroundHwnd))
        {
            ForceForeground(_previousForegroundHwnd);
        }
    }

    private static void ForceForeground(nint targetHwnd)
    {
        if (NativeMethods.SetForegroundWindow(targetHwnd))
        {
            return;
        }

        nint currentFg = NativeMethods.GetForegroundWindow();
        uint fgThread = currentFg != 0 ? NativeMethods.GetWindowThreadProcessId(currentFg, out _) : 0;
        uint ourThread = NativeMethods.GetCurrentThreadId();

        if (fgThread != 0 && fgThread != ourThread)
        {
            NativeMethods.AttachThreadInput(ourThread, fgThread, true);
            try
            {
                NativeMethods.BringWindowToTop(targetHwnd);
                NativeMethods.SetForegroundWindow(targetHwnd);
            }
            finally
            {
                NativeMethods.AttachThreadInput(ourThread, fgThread, false);
            }
        }
        else
        {
            NativeMethods.BringWindowToTop(targetHwnd);
            NativeMethods.SetForegroundWindow(targetHwnd);
        }
    }
}
