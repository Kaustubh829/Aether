using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using PrismOverlay.App.Services;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Composition;

namespace PrismOverlay.App.Controls;

public partial class HydrationTrackerControl : UserControl
{
    private readonly DashboardStateService _state;
    private HydrationTrackingMode _activeMode;
    private int _prevCompletedGlasses;

    public HydrationTrackerControl(DashboardStateService state)
    {
        _state = state;
        _activeMode = state.Config.Settings.Hydration.DefaultMode;
        _prevCompletedGlasses = ComputeCompletedGlasses();

        InitializeComponent();
        BuildModePills();
        Render();
    }

    private void BuildModePills()
    {
        ModePillsPanel.Children.Clear();
        foreach (HydrationTrackingMode mode in Enum.GetValues<HydrationTrackingMode>())
        {
            string label = mode switch
            {
                HydrationTrackingMode.Glasses => "Glass",
                HydrationTrackingMode.Sips => "Sip",
                HydrationTrackingMode.Bottles => "Bottle",
                HydrationTrackingMode.Millilitres => "100 ml",
                _ => "Custom"
            };
            var btn = new Button
            {
                Content = label,
                Style = mode == _activeMode
                    ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                    : (Style)Application.Current.FindResource("GlassButtonStyle"),
                Padding = new Thickness(9, 3, 9, 3),
                FontSize = 11,
                Margin = new Thickness(0, 0, 5, 4)
            };
            btn.Click += (_, _) =>
            {
                _activeMode = mode;
                BuildModePills();
                UpdateLogButtonLabel();
            };
            ModePillsPanel.Children.Add(btn);
        }
        UpdateLogButtonLabel();
    }

    private int GetIncrementMl()
    {
        var hs = _state.Config.Settings.Hydration;
        return _activeMode switch
        {
            HydrationTrackingMode.Glasses => hs.GlassCapacityMl,
            HydrationTrackingMode.Sips => hs.SipSizeMl,
            HydrationTrackingMode.Bottles => hs.BottleCapacityMl,
            HydrationTrackingMode.Millilitres => 100,
            _ => hs.CustomIncrementMl
        };
    }

    private void UpdateLogButtonLabel()
    {
        int ml = GetIncrementMl();
        LogBtn.Content = _activeMode switch
        {
            HydrationTrackingMode.Glasses => $"+1 Glass ({ml} ml)",
            HydrationTrackingMode.Sips => $"+1 Sip ({ml} ml)",
            HydrationTrackingMode.Bottles => $"+1 Bottle ({ml} ml)",
            _ => $"+{ml} ml"
        };
    }

    private int ComputeCompletedGlasses()
    {
        int cap = Math.Max(50, _state.Config.Settings.Hydration.GlassCapacityMl);
        return _state.TodayHydrationMl / cap;
    }

    private void Render()
    {
        var hs = _state.Config.Settings.Hydration;
        int total = _state.TodayHydrationMl;
        int goal = Math.Max(250, hs.DailyGoalMl);
        int remaining = Math.Max(0, goal - total);
        double pct = Math.Clamp(total * 100.0 / goal, 0, 999);

        TotalMlText.Text = $"{total} / {goal} ml";
        RemainingText.Text = remaining > 0
            ? $"{remaining} ml left • {pct:F0}%"
            : $"Goal reached! ({pct:F0}%)";
        RemainingText.Visibility = (hs.ShowRemaining || hs.ShowPercentage) ? Visibility.Visible : Visibility.Collapsed;

        int completedGlasses = ComputeCompletedGlasses();
        CompletedBadge.Visibility = hs.ShowCompletedGlasses ? Visibility.Visible : Visibility.Collapsed;
        CompletedGlassesText.Text = $"×{completedGlasses}";

        int glassCap = Math.Max(50, hs.GlassCapacityMl);
        int currentGlassMl = total % glassCap;
        if (total > 0 && currentGlassMl == 0 && completedGlasses > _prevCompletedGlasses)
        {
            currentGlassMl = glassCap;
        }
        double glassFill = Math.Clamp((double)currentGlassMl / glassCap, 0.0, 1.0);

        DrawDrinkingGlass(glassFill, hs);
        DrawCumulativeGauge(Math.Clamp((double)total / goal, 0.0, 1.0), hs);

        if (completedGlasses > _prevCompletedGlasses)
        {
            PlayGlassCompletionAnimation(hs.CompletionAnimation);
        }
        _prevCompletedGlasses = completedGlasses;
    }

    private void DrawDrinkingGlass(double fillFraction, HydrationSettings hs)
    {
        GlassCanvas.Children.Clear();
        var liquidColor = DesktopAcrylicBackdropService.ParseHexColor(hs.LiquidColorHex, Color.FromRgb(56, 189, 248));

        // Tapered drinking glass outline
        var glassBody = new Polygon
        {
            Points = [new Point(10, 8), new Point(66, 8), new Point(58, 96), new Point(18, 96)],
            Stroke = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
            StrokeThickness = 1.6,
            Fill = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255))
        };
        GlassCanvas.Children.Add(glassBody);

        if (fillFraction > 0.01)
        {
            double topY = 94 - (fillFraction * 80);
            double inset = (topY - 8) / 88.0 * 8.0;
            var waterPoly = new Polygon
            {
                Points =
                [
                    new Point(11 + inset, topY),
                    new Point(65 - inset, topY),
                    new Point(57, 95),
                    new Point(19, 95)
                ],
                Fill = new LinearGradientBrush(
                    Color.FromArgb(215, liquidColor.R, liquidColor.G, liquidColor.B),
                    Color.FromArgb(245, 14, 116, 144),
                    90)
            };
            GlassCanvas.Children.Add(waterPoly);

            if (hs.BubbleEffects)
            {
                for (int i = 0; i < 3; i++)
                {
                    double bx = 26 + i * 11;
                    double by = Math.Min(88, topY + 12 + i * 9);
                    if (by < 92)
                    {
                        var bubble = new Ellipse { Width = 4, Height = 4, Fill = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)) };
                        Canvas.SetLeft(bubble, bx);
                        Canvas.SetTop(bubble, by);
                        GlassCanvas.Children.Add(bubble);
                    }
                }
            }
        }

        // Specular glass reflection streak
        var reflection = new Line
        {
            X1 = 18, Y1 = 14, X2 = 23, Y2 = 88,
            Stroke = new SolidColorBrush(Color.FromArgb(75, 255, 255, 255)),
            StrokeThickness = 2.5,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        GlassCanvas.Children.Add(reflection);
    }

    private void DrawCumulativeGauge(double fraction, HydrationSettings hs)
    {
        GaugeHost.Children.Clear();
        var liquidColor = DesktopAcrylicBackdropService.ParseHexColor(hs.LiquidColorHex, Color.FromRgb(56, 189, 248));
        var accentBrush = new SolidColorBrush(liquidColor);

        if (hs.GaugeStyle == HydrationGaugeStyle.SegmentedBar)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            int segs = 10;
            for (int i = 0; i < segs; i++)
            {
                bool filled = (i + 0.5) / segs <= fraction;
                panel.Children.Add(new Border
                {
                    Width = 14,
                    Height = 10,
                    CornerRadius = new CornerRadius(3),
                    Margin = new Thickness(0, 0, 3, 0),
                    Background = filled ? accentBrush : new SolidColorBrush(Color.FromArgb(36, 255, 255, 255))
                });
            }
            GaugeHost.Children.Add(panel);
        }
        else
        {
            var bar = new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = fraction * 100.0,
                Height = 10,
                Background = new SolidColorBrush(Color.FromArgb(36, 255, 255, 255)),
                Foreground = accentBrush,
                BorderThickness = new Thickness(0)
            };
            GaugeHost.Children.Add(bar);
        }
    }

    private void PlayGlassCompletionAnimation(HydrationCompletionAnim anim)
    {
        if (!_state.Config.Settings.AnimationsEnabled || _state.Config.Settings.ReducedMotion) return;
        if (anim == HydrationCompletionAnim.MinimalFade)
        {
            GlassCanvas.BeginAnimation(OpacityProperty, new DoubleAnimation(0.5, 1.0, TimeSpan.FromMilliseconds(220)));
            return;
        }

        var ease = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 };
        var popUp = new DoubleAnimation(1.0, 1.14, TimeSpan.FromMilliseconds(160)) { AutoReverse = true, EasingFunction = ease };
        GlassScale.BeginAnimation(ScaleTransform.ScaleXProperty, popUp);
        GlassScale.BeginAnimation(ScaleTransform.ScaleYProperty, popUp);
    }

    private void LogBtn_Click(object sender, RoutedEventArgs e)
    {
        int ml = GetIncrementMl();
        _state.WellnessRepo.AddHydrationMl(ml, _activeMode.ToString());
        _state.TodayHydrationMl += ml;
        Render();
    }

    private void UndoBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_state.WellnessRepo.UndoLastTodayHydration())
        {
            _state.TodayHydrationMl = _state.WellnessRepo.GetTodayTotalMl();
            _prevCompletedGlasses = ComputeCompletedGlasses();
            Render();
        }
    }
}
