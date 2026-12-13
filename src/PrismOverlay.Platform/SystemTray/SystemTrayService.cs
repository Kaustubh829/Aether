using System.Runtime.InteropServices;
using PrismOverlay.Core.Interfaces;
using PrismOverlay.Platform.Interop;

namespace PrismOverlay.Platform.SystemTray;

/// <summary>
/// Native Win32 Shell_NotifyIconW tray integration with context menu.
/// Works reliably in unpackaged WinUI 3 applications with zero external dependencies.
/// </summary>
public sealed class SystemTrayService : ISystemTrayService
{
    private const uint TrayIconId = 1;
    private const uint CmdOpen = 1001;
    private const uint CmdHide = 1002;
    private const uint CmdExit = 1003;

    private readonly WindowSubclassHelper _subclass;
    private nint _hwnd;
    private int _handlerId;
    private bool _added;
    private bool _disposed;
    private NativeMethods.NOTIFYICONDATA _nid;

    public event EventHandler? OpenDashboardRequested;
    public event EventHandler? HideDashboardRequested;
    public event EventHandler? ExitRequested;

    public SystemTrayService(WindowSubclassHelper subclass)
    {
        _subclass = subclass;
    }

    public void Initialize(nint windowHandle, string tooltip)
    {
        _hwnd = windowHandle;
        _handlerId = _subclass.AddHandler(OnWindowMessage);

        _nid = new NativeMethods.NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.NOTIFYICONDATA>(),
            hWnd = _hwnd,
            uID = TrayIconId,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP,
            uCallbackMessage = NativeMethods.WM_TRAYICON,
            hIcon = NativeMethods.LoadIconW(0, NativeMethods.IDI_APPLICATION),
            szTip = TruncateTip(tooltip)
        };

        _added = NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_ADD, ref _nid);
    }

    public void UpdateTooltip(string tooltip)
    {
        if (!_added) return;
        _nid.szTip = TruncateTip(tooltip);
        _nid.uFlags = NativeMethods.NIF_TIP;
        NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_MODIFY, ref _nid);
    }

    private bool OnWindowMessage(uint msg, nint wParam, nint lParam)
    {
        if (msg != NativeMethods.WM_TRAYICON) return false;

        uint mouseMsg = (uint)(lParam.ToInt64() & 0xFFFF);
        if (mouseMsg == NativeMethods.WM_LBUTTONUP || mouseMsg == NativeMethods.WM_LBUTTONDBLCLK)
        {
            OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
            return true;
        }

        if (mouseMsg == NativeMethods.WM_RBUTTONUP)
        {
            ShowContextMenu();
            return true;
        }

        return false;
    }

    private void ShowContextMenu()
    {
        nint hMenu = NativeMethods.CreatePopupMenu();
        if (hMenu == 0) return;

        try
        {
            NativeMethods.AppendMenuW(hMenu, NativeMethods.MF_STRING, CmdOpen, "Open Dashboard");
            NativeMethods.AppendMenuW(hMenu, NativeMethods.MF_STRING, CmdHide, "Hide Dashboard");
            NativeMethods.AppendMenuW(hMenu, NativeMethods.MF_SEPARATOR, 0, null);
            NativeMethods.AppendMenuW(hMenu, NativeMethods.MF_STRING, CmdExit, "Exit Aether");

            NativeMethods.GetCursorPos(out var pt);
            NativeMethods.SetForegroundWindow(_hwnd);

            uint cmd = NativeMethods.TrackPopupMenu(
                hMenu,
                NativeMethods.TPM_RIGHTBUTTON | NativeMethods.TPM_RETURNCMD,
                pt.X,
                pt.Y,
                0,
                _hwnd,
                0);

            switch (cmd)
            {
                case CmdOpen:
                    OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case CmdHide:
                    HideDashboardRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case CmdExit:
                    ExitRequested?.Invoke(this, EventArgs.Empty);
                    break;
            }
        }
        finally
        {
            NativeMethods.DestroyMenu(hMenu);
        }
    }

    private static string TruncateTip(string tip) =>
        tip.Length > 120 ? tip[..120] : tip;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_added)
        {
            NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_DELETE, ref _nid);
            _added = false;
        }
        if (_handlerId != 0)
        {
            _subclass.RemoveHandler(_handlerId);
        }
    }
}
