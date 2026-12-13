namespace PrismOverlay.Core.Models;

/// <summary>
/// Represents a physical display monitor in virtual screen coordinates.
/// </summary>
public sealed record MonitorInfoModel(
    nint Handle,
    string DeviceName,
    int X,
    int Y,
    int Width,
    int Height,
    int WorkX,
    int WorkY,
    int WorkWidth,
    int WorkHeight,
    uint DpiX,
    uint DpiY,
    bool IsPrimary)
{
    public double ScaleFactor => DpiX > 0 ? DpiX / 96.0 : 1.0;

    public string DisplayLabel =>
        $"{DeviceName} ({Width}x{Height} @ {Math.Round(ScaleFactor * 100)}%){(IsPrimary ? " [Primary]" : "")}";
}
