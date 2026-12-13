using PrismOverlay.Core.Models;
using Xunit;

namespace PrismOverlay.Tests;

public class OverlayConfigTests
{
    [Fact]
    public void DefaultAppearanceConfig_HasValidDefaults()
    {
        var config = new OverlayAppearanceConfig();

        Assert.InRange(config.BlurIntensity, 0.0, 1.0);
        Assert.InRange(config.DimmingOpacity, 0.0, 0.9);
        Assert.InRange(config.TintOpacity, 0.0, 1.0);
        Assert.InRange(config.LuminosityOpacity, 0.0, 1.0);
        Assert.InRange(config.TransitionDurationMs, 180, 250);
        Assert.Equal(MonitorSelectionMode.ActiveWindow, config.MonitorMode);
    }

    [Fact]
    public void MonitorInfoModel_CalculatesScaleFactorCorrectly()
    {
        var monitor = new MonitorInfoModel(
            Handle: 1,
            DeviceName: @"\\.\DISPLAY1",
            X: 0, Y: 0, Width: 2560, Height: 1440,
            WorkX: 0, WorkY: 0, WorkWidth: 2560, WorkHeight: 1392,
            DpiX: 144, DpiY: 144,
            IsPrimary: true);

        Assert.Equal(1.5, monitor.ScaleFactor);
        Assert.Contains("150%", monitor.DisplayLabel);
        Assert.Contains("[Primary]", monitor.DisplayLabel);
    }
}
