using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Composition;

namespace PrismOverlay.App.Controls;

/// <summary>
/// Renders all 15 creative animated media progress bar styles synchronized to real SMTC playback.
/// Supports click-to-seek and drag-to-seek when the media source supports seeking.
/// </summary>
public partial class CreativeMediaProgressBar : UserControl
{
    private readonly DispatcherTimer _animTimer;
    private double _phase;
    private double _progress; // 0..1
    private bool _isPlaying;
    private bool _canSeek;
    private bool _isDragging;
    private ProgressBarSettings _settings = new();

    public event EventHandler<double>? SeekRequested;

    public CreativeMediaProgressBar()
    {
        InitializeComponent();
        _animTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _animTimer.Tick += (_, _) =>
        {
            if (_isPlaying)
            {
                _phase += 0.14 * Math.Clamp(_settings.AnimationSpeed, 0.2, 3.0);
            }
            Redraw();
        };
        IsVisibleChanged += (_, _) => UpdateTimerState();
    }

    public void UpdateState(double progress, TimeSpan position, TimeSpan duration, bool isPlaying, bool canSeek, ProgressBarSettings settings)
    {
        _progress = Math.Clamp(progress, 0.0, 1.0);
        _isPlaying = isPlaying;
        _canSeek = canSeek;
        _settings = settings;

        ElapsedText.Visibility = settings.ShowTimestamps ? Visibility.Visible : Visibility.Collapsed;
        DurationText.Visibility = settings.ShowTimestamps ? Visibility.Visible : Visibility.Collapsed;
        ElapsedText.Text = FormatTime(position);
        DurationText.Text = duration > TimeSpan.Zero ? FormatTime(duration) : (isPlaying ? "LIVE" : "0:00");
        StyleNameText.Text = FormatStyleName(settings.Style) + (settings.ShowPercentage ? $" • {(int)(_progress * 100)}%" : "");

        UpdateTimerState();
        Redraw();
    }

    private void UpdateTimerState()
    {
        if (IsVisible && _isPlaying) _animTimer.Start();
        else _animTimer.Stop();
    }

    private void RenderCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => Redraw();

    private void Redraw()
    {
        double w = RenderCanvas.ActualWidth;
        double h = RenderCanvas.ActualHeight;
        if (w <= 4 || h <= 4) return;

        RenderCanvas.Children.Clear();
        double cy = h / 2.0;
        double fillW = Math.Clamp(_progress, 0.0, 1.0) * w;
        var playedColor = DesktopAcrylicBackdropService.ParseHexColor(_settings.PlayedColorHex, Color.FromRgb(56, 189, 248));
        var unplayedBrush = new SolidColorBrush(Color.FromArgb(48, 255, 255, 255));
        var playedBrush = new SolidColorBrush(playedColor);
        double thickness = Math.Clamp(_settings.TrackThickness, 2, 16);

        switch (_settings.Style)
        {
            case MediaProgressBarStyle.MovingSnake:
                DrawMovingSnake(w, cy, fillW, playedColor, unplayedBrush);
                break;
            case MediaProgressBarStyle.NeonArrow:
                DrawNeonArrow(w, cy, fillW, playedColor, unplayedBrush);
                break;
            case MediaProgressBarStyle.ElectricPulse:
                DrawElectricPulse(w, cy, fillW, playedColor, unplayedBrush);
                break;
            case MediaProgressBarStyle.Waveform:
                DrawWaveform(w, h, fillW, playedBrush, unplayedBrush);
                break;
            case MediaProgressBarStyle.CometTrail:
                DrawCometTrail(w, cy, fillW, playedColor, unplayedBrush);
                break;
            case MediaProgressBarStyle.LiquidFill:
                DrawLiquidFill(w, cy, fillW, playedColor);
                break;
            case MediaProgressBarStyle.SegmentedLed:
                DrawSegmentedLed(w, h, fillW, playedBrush, unplayedBrush);
                break;
            case MediaProgressBarStyle.MovingParticles:
                DrawMovingParticles(w, cy, fillW, playedColor, unplayedBrush);
                break;
            case MediaProgressBarStyle.RailwayTrack:
                DrawRailwayTrack(w, cy, fillW, playedBrush, unplayedBrush);
                break;
            case MediaProgressBarStyle.RainbowFlow:
                DrawRainbowFlow(w, cy, fillW, thickness, unplayedBrush);
                break;
            case MediaProgressBarStyle.Heartbeat:
                DrawHeartbeat(w, cy, fillW, playedColor, unplayedBrush);
                break;
            case MediaProgressBarStyle.GlowingOrb:
                DrawGlowingOrb(w, cy, fillW, playedColor, thickness, unplayedBrush);
                break;
            case MediaProgressBarStyle.PixelRetro:
                DrawPixelRetro(w, cy, fillW, playedBrush, unplayedBrush);
                break;
            case MediaProgressBarStyle.MinimalLine:
                DrawTrackAndFill(w, cy, fillW, Math.Max(2, thickness * 0.4), 1, playedBrush, unplayedBrush, showHandle: _settings.ShowHandle);
                break;
            default: // LiquidGlass
                DrawTrackAndFill(w, cy, fillW, thickness, _settings.CornerRadius, playedBrush, unplayedBrush, showHandle: _settings.ShowHandle);
                break;
        }
    }

    private void DrawTrackAndFill(double w, double cy, double fillW, double thickness, double radius, Brush played, Brush unplayed, bool showHandle)
    {
        var track = new Border { Width = w, Height = thickness, CornerRadius = new CornerRadius(radius), Background = unplayed };
        Canvas.SetTop(track, cy - thickness / 2);
        RenderCanvas.Children.Add(track);

        if (fillW > 0)
        {
            var fill = new Border
            {
                Width = fillW,
                Height = thickness,
                CornerRadius = new CornerRadius(radius),
                Background = new LinearGradientBrush(
                    Color.FromRgb(56, 189, 248),
                    Color.FromRgb(168, 85, 247),
                    0)
            };
            Canvas.SetTop(fill, cy - thickness / 2);
            RenderCanvas.Children.Add(fill);
        }

        if (showHandle) AddSeekKnob(fillW, cy, Colors.White, 12);
    }

    private void DrawMovingSnake(double w, double cy, double fillW, Color color, Brush unplayed)
    {
        var track = new Line { X1 = 0, Y1 = cy, X2 = w, Y2 = cy, Stroke = unplayed, StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        RenderCanvas.Children.Add(track);

        double snakeLen = Math.Min(fillW, 75);
        double startX = Math.Max(0, fillW - snakeLen);
        var pts = new PointCollection();
        for (double x = startX; x <= fillW; x += 4)
        {
            double wave = Math.Sin((x * 0.16) - _phase) * 4.5 * _settings.AnimationIntensity;
            pts.Add(new Point(x, cy + wave));
        }
        if (pts.Count > 1)
        {
            var body = new Polyline { Points = pts, Stroke = new SolidColorBrush(color), StrokeThickness = 5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            RenderCanvas.Children.Add(body);
        }

        double headY = cy + Math.Sin((fillW * 0.16) - _phase) * 4.5 * _settings.AnimationIntensity;
        var head = new Ellipse { Width = 11, Height = 9, Fill = new SolidColorBrush(Colors.LimeGreen) };
        Canvas.SetLeft(head, Math.Clamp(fillW - 5, 0, w - 11));
        Canvas.SetTop(head, headY - 4.5);
        RenderCanvas.Children.Add(head);
    }

    private void DrawNeonArrow(double w, double cy, double fillW, Color color, Brush unplayed)
    {
        var track = new Line { X1 = 0, Y1 = cy, X2 = w, Y2 = cy, Stroke = unplayed, StrokeThickness = 3 };
        RenderCanvas.Children.Add(track);

        var neon = new Line
        {
            X1 = 0, Y1 = cy, X2 = fillW, Y2 = cy,
            Stroke = new SolidColorBrush(color), StrokeThickness = 4,
            Effect = new DropShadowEffect { Color = color, BlurRadius = 10, ShadowDepth = 0, Opacity = 0.9 }
        };
        RenderCanvas.Children.Add(neon);

        double tipX = Math.Clamp(fillW, 6, w - 2);
        var arrow = new Polygon
        {
            Points = [new Point(tipX - 10, cy - 6), new Point(tipX + 2, cy), new Point(tipX - 10, cy + 6)],
            Fill = Brushes.White
        };
        RenderCanvas.Children.Add(arrow);
    }

    private void DrawElectricPulse(double w, double cy, double fillW, Color color, Brush unplayed)
    {
        RenderCanvas.Children.Add(new Line { X1 = 0, Y1 = cy, X2 = w, Y2 = cy, Stroke = unplayed, StrokeThickness = 3 });
        var pts = new PointCollection();
        for (double x = 0; x <= fillW; x += 6)
        {
            double jitter = Math.Sin(x * 0.7 + _phase * 2.5) * Math.Cos(x * 0.3 - _phase) * 5.0 * _settings.AnimationIntensity;
            pts.Add(new Point(x, cy + jitter));
        }
        if (pts.Count > 1)
        {
            RenderCanvas.Children.Add(new Polyline
            {
                Points = pts,
                Stroke = new SolidColorBrush(color),
                StrokeThickness = 2.5,
                Effect = new DropShadowEffect { Color = color, BlurRadius = 8, ShadowDepth = 0 }
            });
        }
        AddSeekKnob(fillW, cy, color, 10);
    }

    private void DrawWaveform(double w, double h, double fillW, Brush played, Brush unplayed)
    {
        int bars = 36;
        double step = w / bars;
        for (int i = 0; i < bars; i++)
        {
            double x = i * step;
            double amp = 0.3 + 0.65 * Math.Abs(Math.Sin(i * 0.65 + (x <= fillW && _isPlaying ? _phase * 0.4 : 0)));
            double barH = Math.Max(4, h * 0.85 * amp);
            var rect = new Rectangle { Width = Math.Max(2, step - 3), Height = barH, RadiusX = 2, RadiusY = 2, Fill = x <= fillW ? played : unplayed };
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, (h - barH) / 2);
            RenderCanvas.Children.Add(rect);
        }
    }

    private void DrawCometTrail(double w, double cy, double fillW, Color color, Brush unplayed)
    {
        RenderCanvas.Children.Add(new Line { X1 = 0, Y1 = cy, X2 = w, Y2 = cy, Stroke = unplayed, StrokeThickness = 3 });
        double tailLen = Math.Min(fillW, 90);
        var tail = new Line
        {
            X1 = Math.Max(0, fillW - tailLen), Y1 = cy, X2 = fillW, Y2 = cy,
            StrokeThickness = 5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Stroke = new LinearGradientBrush(Colors.Transparent, color, 0)
        };
        RenderCanvas.Children.Add(tail);
        AddSeekKnob(fillW, cy, Colors.White, 13);
    }

    private void DrawLiquidFill(double w, double cy, double fillW, Color color)
    {
        var capsule = new Border
        {
            Width = w, Height = 12, CornerRadius = new CornerRadius(6),
            BorderBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255))
        };
        Canvas.SetTop(capsule, cy - 6);
        RenderCanvas.Children.Add(capsule);

        if (fillW > 2)
        {
            var liq = new Border
            {
                Width = fillW, Height = 10, CornerRadius = new CornerRadius(5),
                Background = new LinearGradientBrush(color, Color.FromRgb(14, 165, 233), 0)
            };
            Canvas.SetLeft(liq, 1);
            Canvas.SetTop(liq, cy - 5);
            RenderCanvas.Children.Add(liq);
        }
    }

    private void DrawSegmentedLed(double w, double h, double fillW, Brush played, Brush unplayed)
    {
        int count = Math.Clamp(_settings.SegmentCount, 8, 48);
        double step = w / count;
        for (int i = 0; i < count; i++)
        {
            double x = i * step;
            var led = new Rectangle { Width = Math.Max(2, step - 2.5), Height = 10, RadiusX = 2, RadiusY = 2, Fill = x <= fillW ? played : unplayed };
            Canvas.SetLeft(led, x);
            Canvas.SetTop(led, (h - 10) / 2);
            RenderCanvas.Children.Add(led);
        }
    }

    private void DrawMovingParticles(double w, double cy, double fillW, Color color, Brush unplayed)
    {
        RenderCanvas.Children.Add(new Line { X1 = 0, Y1 = cy, X2 = w, Y2 = cy, Stroke = unplayed, StrokeThickness = 2 });
        int count = Math.Clamp(_settings.ParticleDensity, 4, 24);
        for (int i = 0; i < count; i++)
        {
            double t = (i / (double)count + (_phase * 0.05)) % 1.0;
            double px = t * fillW;
            double py = cy + Math.Sin(_phase + i) * 5;
            var dot = new Ellipse { Width = 4.5, Height = 4.5, Fill = new SolidColorBrush(color), Opacity = 0.4 + 0.6 * t };
            Canvas.SetLeft(dot, px);
            Canvas.SetTop(dot, py - 2.25);
            RenderCanvas.Children.Add(dot);
        }
        AddSeekKnob(fillW, cy, Colors.White, 10);
    }

    private void DrawRailwayTrack(double w, double cy, double fillW, Brush played, Brush unplayed)
    {
        RenderCanvas.Children.Add(new Line { X1 = 0, Y1 = cy + 3, X2 = w, Y2 = cy + 3, Stroke = unplayed, StrokeThickness = 2 });
        for (double x = 4; x < w; x += 12)
        {
            RenderCanvas.Children.Add(new Line { X1 = x, Y1 = cy + 1, X2 = x, Y2 = cy + 6, Stroke = unplayed, StrokeThickness = 2 });
        }
        RenderCanvas.Children.Add(new Line { X1 = 0, Y1 = cy + 3, X2 = fillW, Y2 = cy + 3, Stroke = played, StrokeThickness = 2.5 });

        var train = new Border { Width = 18, Height = 9, CornerRadius = new CornerRadius(3), Background = played };
        Canvas.SetLeft(train, Math.Clamp(fillW - 9, 0, w - 18));
        Canvas.SetTop(train, cy - 7);
        RenderCanvas.Children.Add(train);
    }

    private void DrawRainbowFlow(double w, double cy, double fillW, double thickness, Brush unplayed)
    {
        var track = new Border { Width = w, Height = thickness, CornerRadius = new CornerRadius(thickness / 2), Background = unplayed };
        Canvas.SetTop(track, cy - thickness / 2);
        RenderCanvas.Children.Add(track);

        if (fillW > 0)
        {
            var grad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5),
                GradientStops =
                [
                    new GradientStop(Color.FromRgb(244, 63, 94), 0.0),
                    new GradientStop(Color.FromRgb(251, 191, 36), 0.33),
                    new GradientStop(Color.FromRgb(52, 211, 153), 0.66),
                    new GradientStop(Color.FromRgb(56, 189, 248), 1.0)
                ]
            };
            var fill = new Border { Width = fillW, Height = thickness, CornerRadius = new CornerRadius(thickness / 2), Background = grad };
            Canvas.SetTop(fill, cy - thickness / 2);
            RenderCanvas.Children.Add(fill);
        }
        AddSeekKnob(fillW, cy, Colors.White, 11);
    }

    private void DrawHeartbeat(double w, double cy, double fillW, Color color, Brush unplayed)
    {
        RenderCanvas.Children.Add(new Line { X1 = 0, Y1 = cy, X2 = w, Y2 = cy, Stroke = unplayed, StrokeThickness = 2 });
        var pts = new PointCollection();
        for (double x = 0; x <= fillW; x += 4)
        {
            double mod = (x + _phase * 12) % 36;
            double dy = mod is > 10 and < 15 ? -7 : mod is >= 15 and < 20 ? 7 : 0;
            pts.Add(new Point(x, cy + dy * _settings.AnimationIntensity));
        }
        if (pts.Count > 1)
        {
            RenderCanvas.Children.Add(new Polyline { Points = pts, Stroke = new SolidColorBrush(color), StrokeThickness = 2.5 });
        }
        AddSeekKnob(fillW, cy, color, 9);
    }

    private void DrawGlowingOrb(double w, double cy, double fillW, Color color, double thickness, Brush unplayed)
    {
        DrawTrackAndFill(w, cy, fillW, Math.Max(4, thickness * 0.7), 4, new SolidColorBrush(color), unplayed, showHandle: false);
        double pulse = 13 + Math.Sin(_phase) * 2.5;
        var orb = new Ellipse
        {
            Width = pulse,
            Height = pulse,
            Fill = new SolidColorBrush(color),
            Effect = new DropShadowEffect { Color = color, BlurRadius = 14, ShadowDepth = 0, Opacity = 0.95 }
        };
        Canvas.SetLeft(orb, Math.Clamp(fillW - pulse / 2, 0, w - pulse));
        Canvas.SetTop(orb, cy - pulse / 2);
        RenderCanvas.Children.Add(orb);
    }

    private void DrawPixelRetro(double w, double cy, double fillW, Brush played, Brush unplayed)
    {
        int block = 8;
        int cols = Math.Max(1, (int)(w / block));
        for (int i = 0; i < cols; i++)
        {
            double x = i * block;
            var px = new Rectangle { Width = block - 2, Height = block - 2, Fill = x <= fillW ? played : unplayed };
            Canvas.SetLeft(px, x);
            Canvas.SetTop(px, cy - (block - 2) / 2.0);
            RenderCanvas.Children.Add(px);
        }
    }

    private void AddSeekKnob(double x, double cy, Color color, double size)
    {
        var knob = new Ellipse
        {
            Width = size,
            Height = size,
            Fill = new SolidColorBrush(color),
            Effect = new DropShadowEffect { Color = color, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.75 }
        };
        Canvas.SetLeft(knob, Math.Clamp(x - size / 2, 0, Math.Max(0, RenderCanvas.ActualWidth - size)));
        Canvas.SetTop(knob, cy - size / 2);
        RenderCanvas.Children.Add(knob);
    }

    private void Control_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!_canSeek) return;
        _isDragging = true;
        CaptureMouse();
        EmitSeek(e.GetPosition(RenderCanvas).X);
    }

    private void Control_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging && _canSeek)
        {
            EmitSeek(e.GetPosition(RenderCanvas).X);
        }
    }

    private void Control_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            ReleaseMouseCapture();
        }
    }

    private void EmitSeek(double x)
    {
        double w = RenderCanvas.ActualWidth;
        if (w <= 0) return;
        double frac = Math.Clamp(x / w, 0.0, 1.0);
        SeekRequested?.Invoke(this, frac);
    }

    private static string FormatTime(TimeSpan ts) =>
        ts.TotalHours >= 1 ? ts.ToString(@"h\:mm\:ss") : ts.ToString(@"m\:ss");

    private static string FormatStyleName(MediaProgressBarStyle s) => s switch
    {
        MediaProgressBarStyle.LiquidGlass => "Liquid Glass",
        MediaProgressBarStyle.MovingSnake => "Moving Snake",
        MediaProgressBarStyle.NeonArrow => "Neon Arrow",
        MediaProgressBarStyle.ElectricPulse => "Electric Pulse",
        MediaProgressBarStyle.Waveform => "Waveform",
        MediaProgressBarStyle.CometTrail => "Comet Trail",
        MediaProgressBarStyle.LiquidFill => "Liquid Fill",
        MediaProgressBarStyle.SegmentedLed => "Segmented LED",
        MediaProgressBarStyle.MovingParticles => "Moving Particles",
        MediaProgressBarStyle.RailwayTrack => "Railway Track",
        MediaProgressBarStyle.RainbowFlow => "Rainbow Flow",
        MediaProgressBarStyle.Heartbeat => "Heartbeat",
        MediaProgressBarStyle.GlowingOrb => "Glowing Orb",
        MediaProgressBarStyle.PixelRetro => "Pixel / Retro",
        MediaProgressBarStyle.MinimalLine => "Minimal Line",
        _ => s.ToString()
    };
}
