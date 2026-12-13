using System.Windows.Controls;
using System.Windows.Threading;

namespace PrismOverlay.App.Controls;

public partial class AetherLogoControl : UserControl
{
    private readonly DispatcherTimer _animTimer;
    private double _t;
    private bool _animate = true;

    public AetherLogoControl()
    {
        InitializeComponent();
        _animTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _animTimer.Tick += (_, _) =>
        {
            _t += 0.06;
            HaloRotate.Angle = (_t * 28.0) % 360.0;
            Canvas.SetLeft(EnergyBlob1, 10 + Math.Sin(_t * 1.4) * 14);
            Canvas.SetTop(EnergyBlob1, 22 + Math.Cos(_t * 1.1) * 18);
            Canvas.SetLeft(EnergyBlob2, 18 + Math.Cos(_t * 1.7) * 12);
            Canvas.SetTop(EnergyBlob2, 12 + Math.Sin(_t * 1.3) * 16);
        };
        IsVisibleChanged += (_, _) => UpdateState();
    }

    public void SetAnimated(bool animate)
    {
        _animate = animate;
        UpdateState();
    }

    private void UpdateState()
    {
        if (IsVisible && _animate) _animTimer.Start();
        else _animTimer.Stop();
    }
}
