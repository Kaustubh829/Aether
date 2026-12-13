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
/// (excluding the overlay itself from capture) + off-UI-thread GDI capture +
/// WPF hardware-accelerated Gaussian BlurEffect.
/// Zero screenshots are saved to disk; capture pauses completely when hidden.
/// </summary>
public sealed class LiveCaptureBackdropService : IOverlayBackdropService
{
    private nint _hwnd;
    private Image? _targetImage;
    private BlurEffect? _blurEffect;
    private MonitorInfoModel? _currentMonitor;
    private OverlayAppearanceConfig _currentConfig = new();

    private Thread? _captureThread;
    private volatile bool _capturing;
    private volatile bool _interactionPriorityActive;
    private volatile int _frameIntervalMs = 45; // ~22 FPS smooth live background without starving UI

    private WriteableBitmap? _bitmap;
    private int _capWidth;
    private int _capHeight;
    private nint _memDc;
    private nint _hBitmap;
    private byte[]? _pixelBuffer;
    private readonly object _bufferLock = new();
    private bool _excludeSupported;
    private int _pendingUpload;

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

    public void SetTargetFps(int fps)
    {
        fps = Math.Clamp(fps, 8, 30);
        _frameIntervalMs = 1000 / fps;
    }

    /// <summary>
    /// Temporarily yields GPU blur bandwidth during active scrolling or slider dragging.
    /// </summary>
    public void SetInteractionPriority(bool active) => _interactionPriorityActive = active;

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

        SetStatus(
            BackdropStatus.ActiveDesktopAcrylic,
            "Active: Off-thread GPU live capture blur (WDA_EXCLUDEFROMCAPTURE).");
        return true;
    }

    public void StartLiveCapture(MonitorInfoModel monitor)
    {
        _currentMonitor = monitor;
        if (!_excludeSupported || _capturing) return;

        _capturing = true;
        _captureThread = new Thread(CaptureLoop)
        {
            IsBackground = true,
            Priority = ThreadPriority.BelowNormal,
            Name = "Aether-LiveBackdropCapture"
        };
        _captureThread.Start();
    }

    public void StopLiveCapture()
    {
        _capturing = false;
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
                "Active: Off-thread GPU live capture blur (WDA_EXCLUDEFROMCAPTURE).");
        }
    }

    private void CaptureLoop()
    {
        while (_capturing)
        {
            var mon = _currentMonitor;
            if (mon is not null && _targetImage is not null && !_interactionPriorityActive)
            {
                // 1/4 resolution (480x270 on 1080p) is ultra-fast and identical under 30-55px Gaussian blur
                int targetW = Math.Max(280, mon.Width / 4);
                int targetH = Math.Max(160, mon.Height / 4);

                CaptureFrameOffThread(mon, targetW, targetH);
            }

            Thread.Sleep(_interactionPriorityActive ? 120 : _frameIntervalMs);
        }
    }

    private void CaptureFrameOffThread(MonitorInfoModel mon, int targetW, int targetH)
    {
        if (Interlocked.CompareExchange(ref _pendingUpload, 1, 0) != 0)
        {
            // Previous UI upload hasn't finished yet; skip frame instead of queueing UI work
            return;
        }

        lock (_bufferLock)
        {
            EnsureGdiBuffers(targetW, targetH);
            if (_memDc == 0 || _hBitmap == 0 || _pixelBuffer is null)
            {
                Interlocked.Exchange(ref _pendingUpload, 0);
                return;
            }

            nint screenDc = NativeMethods.GetDC(0);
            if (screenDc == 0)
            {
                Interlocked.Exchange(ref _pendingUpload, 0);
                return;
            }

            try
            {
                nint oldObj = NativeMethods.SelectObject(_memDc, _hBitmap);
                NativeMethods.SetStretchBltMode(_memDc, NativeMethods.COLORONCOLOR);
                NativeMethods.StretchBlt(
                    _memDc, 0, 0, targetW, targetH,
                    screenDc, mon.X, mon.Y, mon.Width, mon.Height,
                    NativeMethods.SRCCOPY);
                NativeMethods.SelectObject(_memDc, oldObj);

                var bmi = new NativeMethods.BITMAPINFOHEADER
                {
                    biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                    biWidth = targetW,
                    biHeight = -targetH,
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = 0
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
            }
            finally
            {
                NativeMethods.ReleaseDC(0, screenDc);
            }
        }

        _targetImage?.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            try
            {
                if (!_capturing || _targetImage is null) return;
                lock (_bufferLock)
                {
                    if (_pixelBuffer is null) return;
                    if (_bitmap is null || _bitmap.PixelWidth != targetW || _bitmap.PixelHeight != targetH)
                    {
                        _bitmap = new WriteableBitmap(targetW, targetH, 96, 96, PixelFormats.Bgr32, null);
                        _targetImage.Source = _bitmap;
                    }
                    _bitmap.WritePixels(new Int32Rect(0, 0, targetW, targetH), _pixelBuffer, targetW * 4, 0);
                }
            }
            finally
            {
                Interlocked.Exchange(ref _pendingUpload, 0);
            }
        });
    }

    private void EnsureGdiBuffers(int width, int height)
    {
        if (_capWidth == width && _capHeight == height && _memDc != 0 && _hBitmap != 0) return;

        ReleaseGdiResources();
        _capWidth = width;
        _capHeight = height;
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
        lock (_bufferLock)
        {
            ReleaseGdiResources();
            _pixelBuffer = null;
        }
        _bitmap = null;
    }
}
