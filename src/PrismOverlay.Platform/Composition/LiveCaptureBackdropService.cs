using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PrismOverlay.Core.Interfaces;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Interop;

namespace PrismOverlay.Platform.Composition;

/// <summary>
/// Real-time GPU-accelerated live background blur using WDA_EXCLUDEFROMCAPTURE
/// (excluding the overlay itself from capture) + live in-memory frame updates +
/// WPF hardware-accelerated Gaussian BlurEffect.
/// Zero screenshots are saved to disk; capture pauses completely when hidden.
/// </summary>
public sealed class LiveCaptureBackdropService : IOverlayBackdropService
{
    private nint _hwnd;
    private Image? _targetImage;
    private BlurEffect? _blurEffect;
    private DispatcherTimer? _captureTimer;
    private MonitorInfoModel? _currentMonitor;
    private OverlayAppearanceConfig _currentConfig = new();

    private WriteableBitmap? _bitmap;
    private int _capWidth;
    private int _capHeight;
    private nint _memDc;
    private nint _hBitmap;
    private byte[]? _pixelBuffer;
    private bool _excludeSupported;

    public BackdropStatus Status { get; private set; } = BackdropStatus.Uninitialized;
    public string StatusMessage { get; private set; } = "Initializing live blur...";
    public bool IsSupported => _excludeSupported;

    public event EventHandler<BackdropStatus>? StatusChanged;

    public void SetTargetImage(Image image)
    {
        _targetImage = image;
        _blurEffect = new BlurEffect
        {
            KernelType = KernelType.Gaussian,
            RenderingBias = RenderingBias.Performance,
            Radius = Math.Clamp(_currentConfig.BlurIntensity, 0.0, 1.0) * 55.0
        };
        _targetImage.Effect = _blurEffect;
    }

    public bool Attach(object window, OverlayAppearanceConfig initialConfig)
    {
        if (window is not Window wpfWindow)
        {
            throw new ArgumentException("Expected a System.Windows.Window instance.", nameof(window));
        }

        _hwnd = new WindowInteropHelper(wpfWindow).EnsureHandle();
        _currentConfig = initialConfig;

        _excludeSupported = NativeMethods.SetWindowDisplayAffinity(_hwnd, NativeMethods.WDA_EXCLUDEFROMCAPTURE);
        if (!_excludeSupported)
        {
            SetStatus(
                BackdropStatus.UnsupportedHardware,
                "WDA_EXCLUDEFROMCAPTURE was rejected by Windows on this window configuration.");
            return false;
        }

        _captureTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33) // ~30 FPS live background
        };
        _captureTimer.Tick += (_, _) => CaptureFrame();

        SetStatus(
            BackdropStatus.ActiveDesktopAcrylic,
            "Active: Real-time GPU live capture blur (WDA_EXCLUDEFROMCAPTURE).");
        return true;
    }

    public void StartLiveCapture(MonitorInfoModel monitor)
    {
        _currentMonitor = monitor;
        if (!_excludeSupported) return;

        // Capture one frame immediately before showing so there is zero flash
        CaptureFrame();
        _captureTimer?.Start();
    }

    public void StopLiveCapture()
    {
        _captureTimer?.Stop();
    }

    public void UpdateAppearance(OverlayAppearanceConfig config)
    {
        _currentConfig = config;
        if (_blurEffect is not null)
        {
            _blurEffect.Radius = Math.Clamp(config.BlurIntensity, 0.0, 1.0) * 55.0;
        }
    }

    public void RefreshSystemSupport()
    {
        if (_excludeSupported)
        {
            SetStatus(
                BackdropStatus.ActiveDesktopAcrylic,
                "Active: Real-time GPU live capture blur (WDA_EXCLUDEFROMCAPTURE).");
        }
    }

    private void CaptureFrame()
    {
        if (!_excludeSupported || _targetImage is null || _currentMonitor is null) return;

        // Half-resolution capture (e.g. 960x540 for 1920x1080) is 4x faster and ideal for Gaussian blur
        int targetW = Math.Max(320, _currentMonitor.Width / 2);
        int targetH = Math.Max(180, _currentMonitor.Height / 2);

        EnsureBuffers(targetW, targetH);
        if (_bitmap is null || _memDc == 0 || _hBitmap == 0 || _pixelBuffer is null) return;

        nint screenDc = NativeMethods.GetDC(0);
        if (screenDc == 0) return;

        try
        {
            nint oldObj = NativeMethods.SelectObject(_memDc, _hBitmap);
            NativeMethods.SetStretchBltMode(_memDc, NativeMethods.COLORONCOLOR);
            NativeMethods.StretchBlt(
                _memDc, 0, 0, targetW, targetH,
                screenDc, _currentMonitor.X, _currentMonitor.Y, _currentMonitor.Width, _currentMonitor.Height,
                NativeMethods.SRCCOPY);
            NativeMethods.SelectObject(_memDc, oldObj);

            var bmi = new NativeMethods.BITMAPINFOHEADER
            {
                biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                biWidth = targetW,
                biHeight = -targetH, // top-down DIB
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0 // BI_RGB
            };

            var handle = GCHandle.Alloc(_pixelBuffer, GCHandleType.Pinned);
            try
            {
                NativeMethods.GetDIBits(_memDc, _hBitmap, 0, (uint)targetH, handle.AddrOfPinnedObject(), ref bmi, 0);
            }
            finally
            {
                handle.Free();
            }

            _bitmap.WritePixels(new Int32Rect(0, 0, targetW, targetH), _pixelBuffer, targetW * 4, 0);
        }
        finally
        {
            NativeMethods.ReleaseDC(0, screenDc);
        }
    }

    private void EnsureBuffers(int width, int height)
    {
        if (_bitmap is not null && _capWidth == width && _capHeight == height) return;

        ReleaseGdiResources();
        _capWidth = width;
        _capHeight = height;

        _bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgr32, null);
        if (_targetImage is not null)
        {
            _targetImage.Source = _bitmap;
        }

        _pixelBuffer = new byte[width * height * 4];

        nint screenDc = NativeMethods.GetDC(0);
        if (screenDc != 0)
        {
            _memDc = NativeMethods.CreateCompatibleDC(screenDc);
            _hBitmap = NativeMethods.CreateCompatibleBitmap(screenDc, width, height);
            NativeMethods.ReleaseDC(0, screenDc);
        }
    }

    private void ReleaseGdiResources()
    {
        if (_hBitmap != 0)
        {
            NativeMethods.DeleteObject(_hBitmap);
            _hBitmap = 0;
        }
        if (_memDc != 0)
        {
            NativeMethods.DeleteDC(_memDc);
            _memDc = 0;
        }
    }

    private void SetStatus(BackdropStatus status, string message)
    {
        Status = status;
        StatusMessage = message;
        StatusChanged?.Invoke(this, status);
    }

    public void Dispose()
    {
        StopLiveCapture();
        ReleaseGdiResources();
        _bitmap = null;
        _pixelBuffer = null;
    }
}
