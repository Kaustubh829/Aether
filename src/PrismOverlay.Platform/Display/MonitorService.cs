using System.Runtime.InteropServices;
using PrismOverlay.Core.Interfaces;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Interop;

namespace PrismOverlay.Platform.Display;

public sealed class MonitorService : IMonitorService
{
    public IReadOnlyList<MonitorInfoModel> GetMonitors()
    {
        var list = new List<MonitorInfoModel>();
        NativeMethods.EnumDisplayMonitors(0, 0, (nint hMonitor, nint hdc, ref NativeMethods.RECT rect, nint data) =>
        {
            var info = CreateMonitorModel(hMonitor);
            if (info is not null)
            {
                list.Add(info);
            }
            return true;
        }, 0);

        return list;
    }

    public MonitorInfoModel GetTargetMonitor(MonitorSelectionMode mode, string? preferredDeviceName = null)
    {
        var monitors = GetMonitors();
        if (monitors.Count == 0)
        {
            return new MonitorInfoModel(0, "PRIMARY", 0, 0, 1920, 1080, 0, 0, 1920, 1040, 96, 96, true);
        }

        nint targetHandle = 0;
        switch (mode)
        {
            case MonitorSelectionMode.ActiveWindow:
                var fg = NativeMethods.GetForegroundWindow();
                if (fg != 0)
                {
                    targetHandle = NativeMethods.MonitorFromWindow(fg, NativeMethods.MONITOR_DEFAULTTONEAREST);
                }
                break;

            case MonitorSelectionMode.MouseCursor:
                if (NativeMethods.GetCursorPos(out var pt))
                {
                    targetHandle = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);
                }
                break;

            case MonitorSelectionMode.SpecificMonitor when !string.IsNullOrWhiteSpace(preferredDeviceName):
                var matched = monitors.FirstOrDefault(m =>
                    string.Equals(m.DeviceName, preferredDeviceName, StringComparison.OrdinalIgnoreCase));
                if (matched is not null) return matched;
                break;
        }

        if (targetHandle != 0)
        {
            var byHandle = monitors.FirstOrDefault(m => m.Handle == targetHandle);
            if (byHandle is not null) return byHandle;
        }

        return monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors[0];
    }

    public MonitorInfoModel GetMonitorFromWindow(nint hwnd)
    {
        nint hMonitor = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MONITOR_DEFAULTTONEAREST);
        return CreateMonitorModel(hMonitor)
               ?? GetMonitors().FirstOrDefault(m => m.IsPrimary)
               ?? new MonitorInfoModel(0, "PRIMARY", 0, 0, 1920, 1080, 0, 0, 1920, 1040, 96, 96, true);
    }

    private static MonitorInfoModel? CreateMonitorModel(nint hMonitor)
    {
        if (hMonitor == 0) return null;

        var mi = new NativeMethods.MONITORINFOEX
        {
            cbSize = Marshal.SizeOf<NativeMethods.MONITORINFOEX>()
        };

        if (!NativeMethods.GetMonitorInfoW(hMonitor, ref mi))
        {
            return null;
        }

        uint dpiX = 96;
        uint dpiY = 96;
        _ = NativeMethods.GetDpiForMonitor(hMonitor, NativeMethods.MDT_EFFECTIVE_DPI, out dpiX, out dpiY);

        return new MonitorInfoModel(
            Handle: hMonitor,
            DeviceName: mi.szDevice?.TrimEnd('\0') ?? "DISPLAY",
            X: mi.rcMonitor.Left,
            Y: mi.rcMonitor.Top,
            Width: mi.rcMonitor.Right - mi.rcMonitor.Left,
            Height: mi.rcMonitor.Bottom - mi.rcMonitor.Top,
            WorkX: mi.rcWork.Left,
            WorkY: mi.rcWork.Top,
            WorkWidth: mi.rcWork.Right - mi.rcWork.Left,
            WorkHeight: mi.rcWork.Bottom - mi.rcWork.Top,
            DpiX: dpiX,
            DpiY: dpiY,
            IsPrimary: (mi.dwFlags & NativeMethods.MONITORINFOF_PRIMARY) != 0);
    }
}
