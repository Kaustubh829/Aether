using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using PrismOverlay.Core.Interfaces;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Interop;

namespace PrismOverlay.Platform.Composition;

/// <summary>
/// Provides real-time live background blur on Windows 11 for frameless transparent WPF windows
/// using SetWindowCompositionAttribute (ACCENT_ENABLE_ACRYLICBLURBEHIND).
/// </summary>
public sealed class DesktopAcrylicBackdropService : IOverlayBackdropService
{
    private nint _hwnd;
    private OverlayAppearanceConfig _currentConfig = new();

    public BackdropStatus Status { get; private set; } = BackdropStatus.Uninitialized;
    public string StatusMessage { get; private set; } = "Initializing backdrop...";
    public bool IsSupported => Environment.OSVersion.Version.Build >= 19041;

    public event EventHandler<BackdropStatus>? StatusChanged;

    public bool Attach(object window, OverlayAppearanceConfig initialConfig)
    {
        if (window is not Window wpfWindow)
        {
            throw new ArgumentException("Expected a System.Windows.Window instance.", nameof(window));
        }

        _hwnd = new WindowInteropHelper(wpfWindow).EnsureHandle();
        _currentConfig = initialConfig;

        try
        {
            var source = HwndSource.FromHwnd(_hwnd);
            if (source?.CompositionTarget is not null)
            {
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
            }

            ApplyAccentPolicy(initialConfig);
            RefreshSystemSupport();
            return true;
        }
        catch (Exception ex)
        {
            SetStatus(BackdropStatus.Error, $"Failed to attach Acrylic blur: {ex.Message}");
            return false;
        }
    }

    public void UpdateAppearance(OverlayAppearanceConfig config)
    {
        _currentConfig = config;
        if (_hwnd == 0) return;
        ApplyAccentPolicy(config);
    }

    public void RefreshSystemSupport()
    {
        if (!IsSupported)
        {
            SetStatus(
                BackdropStatus.UnsupportedHardware,
                "Windows 10 2004+ / Windows 11 is required for Desktop Acrylic.");
            return;
        }

        if (!IsWindowsTransparencyEnabled())
        {
            SetStatus(
                BackdropStatus.TransparencyDisabledInWindows,
                "Windows 'Transparency effects' are disabled in Personalization > Colors. Live blur is paused by Windows.");
            return;
        }

        SetStatus(
            BackdropStatus.ActiveDesktopAcrylic,
            "Active: Native Windows DWM Acrylic Composition (real-time live blur).");
    }

    private void ApplyAccentPolicy(OverlayAppearanceConfig config)
    {
        if (_hwnd == 0) return;

        var tint = ParseHexColor(config.TintColorHex, Color.FromRgb(15, 23, 42));
        // Keep DWM acrylic alpha light (default ~12-20%) so live moving content behind blurs cleanly
        double alphaNorm = Math.Clamp((config.TintOpacity * 0.5) + (config.LuminosityOpacity * 0.15), 0.04, 0.85);
        byte alpha = (byte)Math.Round(alphaNorm * 255);

        uint abgr = ((uint)alpha << 24) | ((uint)tint.B << 16) | ((uint)tint.G << 8) | tint.R;

        var accent = new NativeMethods.ACCENT_POLICY
        {
            AccentState = config.BlurIntensity >= 0.15
                ? NativeMethods.AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND
                : NativeMethods.AccentState.ACCENT_ENABLE_TRANSPARENTGRADIENT,
            AccentFlags = 2,
            GradientColor = abgr,
            AnimationId = 0
        };

        int size = Marshal.SizeOf<NativeMethods.ACCENT_POLICY>();
        nint ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(accent, ptr, false);
            var data = new NativeMethods.WINDOWCOMPOSITIONATTRIBDATA
            {
                Attribute = NativeMethods.WindowCompositionAttribute.WCA_ACCENT_POLICY,
                Data = ptr,
                SizeOfData = size
            };
            NativeMethods.SetWindowCompositionAttribute(_hwnd, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    private static bool IsWindowsTransparencyEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("EnableTransparency") is int val)
            {
                return val != 0;
            }
        }
        catch
        {
            // Assume enabled if unreadable
        }
        return true;
    }

    public static Color ParseHexColor(string hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        string clean = hex.Trim().TrimStart('#');
        if (clean.Length == 6 && uint.TryParse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
        {
            return Color.FromRgb((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));
        }
        if (clean.Length == 8 && uint.TryParse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint argb))
        {
            return Color.FromArgb((byte)((argb >> 24) & 0xFF), (byte)((argb >> 16) & 0xFF), (byte)((argb >> 8) & 0xFF), (byte)(argb & 0xFF));
        }
        return fallback;
    }

    private void SetStatus(BackdropStatus status, string message)
    {
        Status = status;
        StatusMessage = message;
        StatusChanged?.Invoke(this, status);
    }

    public void Dispose()
    {
        _hwnd = 0;
    }
}
