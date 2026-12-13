using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PrismOverlay.App.Services;
using PrismOverlay.App.Widgets;
using PrismOverlay.Core.Interfaces;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Composition;
using PrismOverlay.Platform.GlobalHotkeys;
using PrismOverlay.Platform.Interop;
using PrismOverlay.Platform.Monitoring;
using PrismOverlay.Platform.SystemTray;
using PrismOverlay.Platform.WindowManagement;

namespace PrismOverlay.App;

public partial class OverlayWindow : Window
{
    private const int WM_MOUSEHWHEEL = 0x020E;

    private readonly IMonitorService _monitorService;
    private readonly LiveCaptureBackdropService _backdropService;
    private readonly IStartupService _startupService;
    private readonly DashboardStateService _state;
    private readonly PerformanceDiagnosticsService _perfDiag;
    private readonly OverlayAppearanceConfig _appearanceConfig;
    private readonly Action _exitAction;

    private double _targetScrollOffset;
    private bool _scrollAnimating;

    private OverlayWindowHelper? _windowHelper;
    private WindowSubclassHelper? _subclassHelper;
    private GlobalHotkeyService? _hotkeyService;
    private SystemTrayService? _trayService;
    private WidgetHostFactory? _widgetFactory;
    private DispatcherTimer? _clockTimer;

    private bool _isVisible;
    private bool _isAnimating;
    private bool _isInitialized;
    private bool _isEditMode;
    private string _activePageId = "overview";
    private DateTime _lastSwipeUtc = DateTime.MinValue;

    public OverlayWindow(
        IMonitorService monitorService,
        LiveCaptureBackdropService backdropService,
        IStartupService startupService,
        DashboardStateService state,
        PerformanceDiagnosticsService perfDiag,
        OverlayAppearanceConfig appearanceConfig,
        Action exitAction)
    {
        _monitorService = monitorService;
        _backdropService = backdropService;
        _startupService = startupService;
        _state = state;
        _perfDiag = perfDiag;
        _appearanceConfig = appearanceConfig;
        _exitAction = exitAction;

        InitializeComponent();
    }

    public void InitializeOverlay()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        _windowHelper = new OverlayWindowHelper(this);
        _subclassHelper = new WindowSubclassHelper(_windowHelper.Hwnd);

        // Attach GPU live capture blur (WDA_EXCLUDEFROMCAPTURE + BlurEffect)
        _backdropService.SetTargetImage(LiveBackdropImage);
        _backdropService.Attach(this, _appearanceConfig);

        // Initialize clipboard listener
        _state.Utilities.InitializeClipboardListener(_windowHelper.Hwnd, _subclassHelper);

        // Two-finger horizontal touchpad swipe via WM_MOUSEHWHEEL
        _subclassHelper.AddHandler((msg, wParam, _) =>
        {
            if (msg == WM_MOUSEHWHEEL && _state.Config.Settings.TwoFingerSwipeEnabled && _isVisible)
            {
                short delta = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
                if (Math.Abs(delta) >= 60 && (DateTime.UtcNow - _lastSwipeUtc).TotalMilliseconds > 420)
                {
                    _lastSwipeUtc = DateTime.UtcNow;
                    int dir = delta > 0 ? 1 : -1;
                    if (!_state.Config.Settings.NaturalSwipeDirection) dir = -dir;
                    Dispatcher.Invoke(() => StepPage(dir));
                }
            }
            return false;
        });

        // Universal Global Hotkey: Ctrl + Alt + Space
        _hotkeyService = new GlobalHotkeyService(_subclassHelper);
        _hotkeyService.Initialize(_windowHelper.Hwnd, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, NativeMethods.VK_SPACE);
        _hotkeyService.ToggleOverlayRequested += (_, _) => Dispatcher.Invoke(ToggleOverlay);

        // System Tray
        _trayService = new SystemTrayService(_subclassHelper);
        _trayService.Initialize(_windowHelper.Hwnd, $"Aether ({_hotkeyService.ActiveShortcutLabel})");
        _trayService.OpenDashboardRequested += (_, _) => Dispatcher.Invoke(ShowOverlay);
        _trayService.HideDashboardRequested += (_, _) => Dispatcher.Invoke(HideOverlay);
        _trayService.ExitRequested += (_, _) => Dispatcher.Invoke(_exitAction);

        // Widget factory & overlays
        _widgetFactory = new WidgetHostFactory(_state, RebuildActivePage, HideOverlay, SwitchToPage);

        WidgetLibraryOverlay.CloseRequested += (_, _) => WidgetLibraryOverlay.Visibility = Visibility.Collapsed;
        WidgetLibraryOverlay.LayoutChanged += (_, _) => RebuildActivePage();

        SettingsCenterOverlay.CloseRequested += (_, _) => CloseSettingsAnimated();
        SettingsCenterOverlay.AppearanceChanged += (_, _) => ApplyAllAppearance();
        SettingsCenterOverlay.LayoutChanged += (_, _) => RebuildActivePage();
        SettingsCenterOverlay.PreviewStartupRequested += (_, _) => ShowStartupSplash(isPreview: true);
        SettingsCenterOverlay.Initialize(_state, _startupService, _backdropService, BuildDiagnosticsSummary());

        _state.ReminderDue += (_, rem) =>
        {
            Dispatcher.Invoke(() =>
            {
                UpdateNotificationBell();
                if (_state.Config.Settings.FloatingReminderPopupsEnabled)
                {
                    new FloatingReminderWindow(_state, rem).Show();
                }
            });
        };
        _state.DataChanged += (_, _) => Dispatcher.Invoke(UpdateNotificationBell);

        _activePageId = _state.Config.Settings.ActivePageId;
        if (_state.Config.Pages.All(p => p.Id != _activePageId))
        {
            _activePageId = _state.Config.Pages.First().Id;
        }

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => UpdateHeaderClock();
        _clockTimer.Start();

        ApplyAllAppearance();
        BuildPageTabs();
        RebuildActivePage();
    }

    public void ToggleOverlay()
    {
        if (_isVisible) HideOverlay();
        else ShowOverlay();
    }

    public void ShowOverlay()
    {
        if (_windowHelper is null || _isAnimating) return;

        _windowHelper.CapturePreviousForegroundWindow();
        var monitor = _monitorService.GetTargetMonitor(
            _appearanceConfig.MonitorMode,
            _appearanceConfig.PreferredMonitorDeviceName);

        var bgMode = _state.Config.Settings.BackgroundMode;
        if (bgMode is BackgroundMode.LiveApplicationBlur or BackgroundMode.Hybrid)
        {
            _backdropService.StartLiveCapture(monitor);
        }

        _windowHelper.ShowOnMonitor(monitor);
        _isVisible = true;
        _state.IsOverlayVisible = true;
        _perfDiag.StartFrameTracking();

        SettingsCenterOverlay.UpdateDiagnostics(BuildDiagnosticsSummary(monitor));
        UpdateHeaderClock();
        PlayOpenAnimation();
        Activate();
    }

    public void HideOverlay()
    {
        if (_windowHelper is null || !_isVisible || _isAnimating) return;

        PlayCloseAnimation(() =>
        {
            _isVisible = false;
            _state.IsOverlayVisible = false;
            _perfDiag.StopFrameTracking();
            _backdropService.StopLiveCapture();
            _windowHelper.HideAndRestoreFocus();
        });
    }

    private void UpdateHeaderClock()
    {
        var now = DateTime.Now;
        ClockText.Text = _state.Config.Settings.Use24HourClock ? now.ToString("HH:mm") : now.ToString("hh:mm tt");
        string greeting = now.Hour < 12 ? "Good Morning" : now.Hour < 17 ? "Good Afternoon" : "Good Evening";
        DateGreetingText.Visibility = _state.Config.Settings.ShowGreeting ? Visibility.Visible : Visibility.Collapsed;
        DateGreetingText.Text = $"{now:dddd, MMM d} • {greeting}";
    }

    private void BuildPageTabs()
    {
        PageTabsPanel.Children.Clear();
        foreach (var page in _state.Config.Pages.OrderBy(p => p.Order))
        {
            var btn = new Button
            {
                Content = $"{page.Icon} {page.Name}",
                Style = page.Id == _activePageId
                    ? (Style)FindResource("AccentPillButtonStyle")
                    : (Style)FindResource("GlassButtonStyle"),
                Margin = new Thickness(0, 0, 6, 0)
            };
            btn.Click += (_, _) => SwitchToPage(page.Id);
            PageTabsPanel.Children.Add(btn);
        }
    }

    private void SwitchToPage(string pageId)
    {
        if (_state.Config.Pages.All(p => p.Id != pageId)) return;
        _activePageId = pageId;
        _state.Config.Settings.ActivePageId = pageId;
        _state.Config.SaveSettings();
        BuildPageTabs();
        RebuildActivePage();

        if (_state.Config.Settings.AnimationsEnabled && !_state.Config.Settings.ReducedMotion)
        {
            WidgetCanvas.BeginAnimation(OpacityProperty, new DoubleAnimation(0.35, 1.0, TimeSpan.FromMilliseconds(180)));
        }
    }

    private void StepPage(int delta)
    {
        var ordered = _state.Config.Pages.OrderBy(p => p.Order).ToList();
        int idx = ordered.FindIndex(p => p.Id == _activePageId);
        if (idx < 0) idx = 0;
        int next = (idx + delta + ordered.Count) % ordered.Count;
        SwitchToPage(ordered[next].Id);
    }

    private void RebuildActivePage()
    {
        if (_widgetFactory is null) return;
        _widgetFactory.DisposeActivePageSubscriptions();
        WidgetCanvas.Children.Clear();

        var page = _state.Config.Pages.FirstOrDefault(p => p.Id == _activePageId) ?? _state.Config.Pages.First();
        if (page.Widgets.All(w => w.WidgetId != "audio_visualizer"))
        {
            _state.Visualizer.Stop();
        }
        foreach (var inst in page.Widgets.Where(w => w.IsVisible))
        {
            WidgetCanvas.Children.Add(_widgetFactory.BuildWidgetCard(inst, page, _isEditMode));
        }
    }

    private void ApplyAllAppearance()
    {
        var s = _state.Config.Settings;

        // 1. Theme colors & glass
        switch (s.Theme)
        {
            case ThemeKind.FluentAcrylic:
                Application.Current.Resources["AccentBrush"] = new SolidColorBrush(Color.FromRgb(96, 165, 250));
                Application.Current.Resources["TileBackgroundBrush"] = new SolidColorBrush(Color.FromArgb((byte)Math.Round(s.GlassOpacity * 255), 24, 24, 27));
                break;
            case ThemeKind.MinimalFrosted:
                Application.Current.Resources["AccentBrush"] = new SolidColorBrush(Color.FromRgb(226, 232, 240));
                Application.Current.Resources["TileBackgroundBrush"] = new SolidColorBrush(Color.FromArgb((byte)Math.Round(s.GlassOpacity * 255), 255, 255, 255));
                break;
            case ThemeKind.Futuristic:
                Application.Current.Resources["AccentBrush"] = new SolidColorBrush(Color.FromRgb(34, 211, 238));
                Application.Current.Resources["TileBackgroundBrush"] = new SolidColorBrush(Color.FromArgb((byte)Math.Round(Math.Max(0.22, s.GlassOpacity) * 255), 10, 15, 35));
                break;
            default:
                var accent = DesktopAcrylicBackdropService.ParseHexColor(s.PrimaryAccentHex, Color.FromRgb(56, 189, 248));
                Application.Current.Resources["AccentBrush"] = new SolidColorBrush(accent);
                Application.Current.Resources["TileBackgroundBrush"] = new SolidColorBrush(Color.FromArgb((byte)Math.Round(s.GlassOpacity * 255), 255, 255, 255));
                break;
        }

        // 2. Margins & visibility
        OverlayContent.Margin = new Thickness(s.OuterMargin, Math.Max(12, s.OuterMargin - 4), s.OuterMargin, Math.Max(12, s.OuterMargin - 6));
        DockBar.Visibility = s.ShowDock ? Visibility.Visible : Visibility.Collapsed;

        // 3. 6-Mode Background System & Performance Profile
        int targetBackdropFps = s.PerformanceMode switch
        {
            PerformanceMode.UltraLightweight => 12,
            PerformanceMode.HighPerformance => 16,
            PerformanceMode.UltraVisual => 28,
            _ => 22
        };
        _backdropService.SetTargetFps(targetBackdropFps);

        _appearanceConfig.BlurIntensity = s.LiveBlurIntensity;
        _appearanceConfig.DimmingOpacity = s.BackgroundDimming;
        _appearanceConfig.TintColorHex = s.TintColorHex;
        _appearanceConfig.TintOpacity = s.TintOpacity;
        _appearanceConfig.TransitionDurationMs = s.TransitionDurationMs;
        _appearanceConfig.ReducedMotion = s.ReducedMotion;
        _backdropService.UpdateAppearance(_appearanceConfig);

        switch (s.BackgroundMode)
        {
            case BackgroundMode.CustomImage when !string.IsNullOrWhiteSpace(s.CustomImagePath) && System.IO.File.Exists(s.CustomImagePath):
                _backdropService.StopLiveCapture();
                LiveBackdropImage.Visibility = Visibility.Collapsed;
                CustomBackgroundLayer.Visibility = Visibility.Visible;
                CustomBackgroundLayer.Opacity = 1.0;
                CustomBackgroundLayer.Background = new ImageBrush(new BitmapImage(new Uri(s.CustomImagePath))) { Stretch = Stretch.UniformToFill };
                CustomBackgroundLayer.Effect = new BlurEffect { Radius = s.CustomImageBlur * 50 };
                break;

            case BackgroundMode.Hybrid when !string.IsNullOrWhiteSpace(s.CustomImagePath) && System.IO.File.Exists(s.CustomImagePath):
                LiveBackdropImage.Visibility = Visibility.Visible;
                CustomBackgroundLayer.Visibility = Visibility.Visible;
                CustomBackgroundLayer.Opacity = Math.Clamp(s.HybridImageOpacity, 0.05, 0.90);
                CustomBackgroundLayer.Background = new ImageBrush(new BitmapImage(new Uri(s.CustomImagePath))) { Stretch = Stretch.UniformToFill };
                CustomBackgroundLayer.Effect = new BlurEffect { Radius = s.CustomImageBlur * 40 };
                if (_isVisible && _windowHelper is not null)
                    _backdropService.StartLiveCapture(_monitorService.GetMonitorFromWindow(_windowHelper.Hwnd));
                break;

            case BackgroundMode.GradientBackground:
                _backdropService.StopLiveCapture();
                LiveBackdropImage.Visibility = Visibility.Collapsed;
                CustomBackgroundLayer.Visibility = Visibility.Visible;
                CustomBackgroundLayer.Opacity = 1.0;
                CustomBackgroundLayer.Effect = null;
                CustomBackgroundLayer.Background = new LinearGradientBrush(
                    DesktopAcrylicBackdropService.ParseHexColor(s.GradientStartHex, Color.FromRgb(15, 23, 42)),
                    DesktopAcrylicBackdropService.ParseHexColor(s.GradientEndHex, Color.FromRgb(30, 58, 138)),
                    45);
                break;

            default: // LiveApplicationBlur (Default)
                CustomBackgroundLayer.Visibility = Visibility.Collapsed;
                LiveBackdropImage.Visibility = Visibility.Visible;
                if (_isVisible && _windowHelper is not null)
                    _backdropService.StartLiveCapture(_monitorService.GetMonitorFromWindow(_windowHelper.Hwnd));
                break;
        }

        DimmingLayer.Opacity = Math.Clamp(s.BackgroundDimming, 0.0, 0.90);
        TintLayer.Background = new SolidColorBrush(DesktopAcrylicBackdropService.ParseHexColor(s.TintColorHex, Color.FromRgb(15, 23, 42)));
        TintLayer.Opacity = Math.Clamp(s.TintOpacity, 0.0, 0.90);

        PageScroller.VerticalScrollBarVisibility = s.ScrollbarMode switch
        {
            ScrollbarVisibilityMode.VisibleAccessible => ScrollBarVisibility.Visible,
            ScrollbarVisibilityMode.AutoWhileScrolling => ScrollBarVisibility.Auto,
            _ => ScrollBarVisibility.Hidden
        };
    }

    private void PageScroller_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (!_state.Config.Settings.SmoothInertialScroll) return;
        if (e.OriginalSource is DependencyObject dep)
        {
            var cur = dep;
            while (cur is not null && cur != PageScroller)
            {
                if (cur is Slider) return; // Don't hijack slider wheel
                cur = VisualTreeHelper.GetParent(cur);
            }
        }

        e.Handled = true;
        if (!_scrollAnimating)
        {
            _targetScrollOffset = PageScroller.VerticalOffset;
            _scrollAnimating = true;
            _backdropService.SetInteractionPriority(true);
            CompositionTarget.Rendering += OnSmoothScrollFrame;
        }

        double step = -e.Delta * 0.65 * Math.Clamp(_state.Config.Settings.ScrollSensitivity, 0.3, 2.5);
        _targetScrollOffset = Math.Clamp(_targetScrollOffset + step, 0, PageScroller.ScrollableHeight);
    }

    private void OnSmoothScrollFrame(object? sender, EventArgs e)
    {
        double current = PageScroller.VerticalOffset;
        double diff = _targetScrollOffset - current;
        if (Math.Abs(diff) < 0.75)
        {
            PageScroller.ScrollToVerticalOffset(_targetScrollOffset);
            _scrollAnimating = false;
            _backdropService.SetInteractionPriority(false);
            CompositionTarget.Rendering -= OnSmoothScrollFrame;
            return;
        }

        PageScroller.ScrollToVerticalOffset(current + diff * 0.24);
    }

    private string BuildDiagnosticsSummary(MonitorInfoModel? monitor = null)
    {
        var snap = _perfDiag.GetSnapshot();
        var activePage = _state.Config.Pages.FirstOrDefault(p => p.Id == _activePageId);
        int activeCount = activePage?.Widgets.Count(w => w.IsVisible) ?? 0;
        return $"Backdrop: {_backdropService.StatusMessage}\n" +
               $"Global Hotkey: {_hotkeyService?.ActiveShortcutLabel ?? "Unregistered"} {(_hotkeyService?.ConflictMessage is not null ? $"({_hotkeyService.ConflictMessage})" : "")}\n" +
               $"Startup Registration: {(_startupService.IsStartupEnabled() ? "Enabled (HKCU\\...\\Run\\Aether)" : "Disabled")}\n" +
               $"Active Monitor: {monitor?.DisplayLabel ?? "Primary"}\n" +
               $"Performance Profile: {_state.Config.Settings.PerformanceMode}\n" +
               $"Live Frame Pacing: {snap.CurrentFps} FPS (Avg {snap.AverageFrameMs} ms | P95 {snap.P95FrameMs} ms)\n" +
               $"Process CPU: {snap.ProcessCpuPercent}% | Memory: {snap.MemoryMb} MB | GC: {snap.Gen0Collections}/{snap.Gen1Collections}/{snap.Gen2Collections}\n" +
               $"Active Widgets on Page: {activeCount}";
    }

    // --- HEADER & COMMANDS ---
    private void OpenWidgetLibrary_Click(object sender, RoutedEventArgs e)
    {
        var page = _state.Config.Pages.FirstOrDefault(p => p.Id == _activePageId) ?? _state.Config.Pages.First();
        WidgetLibraryOverlay.Initialize(_state, page);
        WidgetLibraryOverlay.Visibility = WidgetLibraryOverlay.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ToggleEditLayout_Click(object sender, RoutedEventArgs e)
    {
        _isEditMode = !_isEditMode;
        EditLayoutBtn.Style = _isEditMode ? (Style)FindResource("AccentPillButtonStyle") : (Style)FindResource("GlassButtonStyle");
        EditLayoutBtn.Content = _isEditMode ? "✓ Done Editing" : "✎ Edit Layout";
        RebuildActivePage();
    }

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        if (SettingsCenterOverlay.Visibility == Visibility.Visible)
        {
            CloseSettingsAnimated();
        }
        else
        {
            SettingsCenterOverlay.BeginEditingSession();
            SettingsCenterOverlay.Visibility = Visibility.Visible;
            if (_state.Config.Settings.AnimationsEnabled && !_state.Config.Settings.ReducedMotion)
            {
                var dur = TimeSpan.FromMilliseconds(200);
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                SettingsSlideTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-540, 0, dur) { EasingFunction = ease });
                SettingsCenterOverlay.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, dur));
            }
            else
            {
                SettingsSlideTransform.X = 0;
                SettingsCenterOverlay.Opacity = 1;
            }
        }
    }

    private void CloseSettingsAnimated()
    {
        if (_state.Config.Settings.AnimationsEnabled && !_state.Config.Settings.ReducedMotion)
        {
            var dur = TimeSpan.FromMilliseconds(160);
            var slide = new DoubleAnimation(0, -540, dur) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            slide.Completed += (_, _) => SettingsCenterOverlay.Visibility = Visibility.Collapsed;
            SettingsSlideTransform.BeginAnimation(TranslateTransform.XProperty, slide);
            SettingsCenterOverlay.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, dur));
        }
        else
        {
            SettingsCenterOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void QuickTheme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag && Enum.TryParse<ThemeKind>(tag, out var tk))
        {
            _state.Config.Settings.Theme = tk;
            _state.Config.SaveSettings();
            ApplyAllAppearance();
        }
    }

    private void UniversalSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(UniversalSearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UniversalSearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        string cmd = UniversalSearchBox.Text.Trim();
        if (string.IsNullOrEmpty(cmd)) return;

        string lower = cmd.ToLowerInvariant();
        if (lower == "water +1") { _state.Water.Glasses++; _state.Repo.SaveWater(_state.Water); }
        else if (lower.StartsWith("volume ") && int.TryParse(lower[7..].Trim(), out int vol)) _state.Audio.SetMasterVolume(Math.Clamp(vol, 0, 100));
        else if (lower.StartsWith("timer ") && int.TryParse(lower[6..].Trim(), out int mins))
        {
            _state.PomoDurationSec = Math.Clamp(mins, 1, 180) * 60;
            _state.PomoRemainingSec = _state.PomoDurationSec;
            _state.PomoRunning = true;
            _state.PomoLastTickUtc = DateTime.UtcNow;
        }
        else if (lower.StartsWith("add task "))
        {
            _state.Tasks.Insert(0, _state.Repo.AddTask(cmd[9..]));
            RebuildActivePage();
        }
        else if (lower.StartsWith("theme "))
        {
            string t = lower[6..].Trim();
            if (t.Contains("liquid")) _state.Config.Settings.Theme = ThemeKind.LiquidGlass;
            else if (t.Contains("fluent")) _state.Config.Settings.Theme = ThemeKind.FluentAcrylic;
            else if (t.Contains("minimal")) _state.Config.Settings.Theme = ThemeKind.MinimalFrosted;
            else if (t.Contains("futur")) _state.Config.Settings.Theme = ThemeKind.Futuristic;
            _state.Config.SaveSettings();
            ApplyAllAppearance();
        }

        UniversalSearchBox.Text = string.Empty;
    }

    private void PlayOpenAnimation()
    {
        if (_appearanceConfig.ReducedMotion || !_state.Config.Settings.AnimationsEnabled || _appearanceConfig.TransitionDurationMs <= 0)
        {
            OverlayContent.Opacity = 1.0;
            ContentScale.ScaleX = 1.0;
            ContentScale.ScaleY = 1.0;
            return;
        }

        var duration = TimeSpan.FromMilliseconds(Math.Clamp(_appearanceConfig.TransitionDurationMs, 80, 500));
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        OverlayContent.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = ease });
        ContentScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.035, 1.0, duration) { EasingFunction = ease });
        ContentScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.035, 1.0, duration) { EasingFunction = ease });
    }

    private void PlayCloseAnimation(Action onCompleted)
    {
        if (_appearanceConfig.ReducedMotion || !_state.Config.Settings.AnimationsEnabled || _appearanceConfig.TransitionDurationMs <= 0)
        {
            onCompleted();
            return;
        }

        _isAnimating = true;
        var duration = TimeSpan.FromMilliseconds(Math.Clamp(_appearanceConfig.TransitionDurationMs - 40, 60, 400));
        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
        var opacityAnim = new DoubleAnimation(1.0, 0.0, duration) { EasingFunction = ease };
        opacityAnim.Completed += (_, _) => { _isAnimating = false; onCompleted(); };

        OverlayContent.BeginAnimation(OpacityProperty, opacityAnim);
        ContentScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, 1.025, duration) { EasingFunction = ease });
        ContentScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, 1.025, duration) { EasingFunction = ease });
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (StartupSplashLayer.Visibility == Visibility.Visible) StartupSplashLayer.Visibility = Visibility.Collapsed;
            else if (NotificationPopup.Visibility == Visibility.Visible) NotificationPopup.Visibility = Visibility.Collapsed;
            else if (WidgetLibraryOverlay.Visibility == Visibility.Visible) WidgetLibraryOverlay.Visibility = Visibility.Collapsed;
            else if (SettingsCenterOverlay.Visibility == Visibility.Visible) CloseSettingsAnimated();
            else HideOverlay();
        }
        else if (e.Key == Key.K && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            e.Handled = true;
            UniversalSearchBox.Focus();
        }
        else if (e.Key == Key.Left && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            e.Handled = true;
            StepPage(-1);
        }
        else if (e.Key == Key.Right && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            e.Handled = true;
            StepPage(1);
        }
    }

    private void NotificationBell_Click(object sender, RoutedEventArgs e)
    {
        if (NotificationPopup.Visibility == Visibility.Visible)
        {
            NotificationPopup.Visibility = Visibility.Collapsed;
            return;
        }
        NotificationListPanel.Children.Clear();
        if (_state.Notifications.Count == 0)
        {
            NotificationListPanel.Children.Add(new TextBlock { Text = "No notifications yet.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
        }
        else
        {
            foreach (var n in _state.Notifications.Take(12))
            {
                n.IsRead = true;
                NotificationListPanel.Children.Add(new TextBlock
                {
                    Text = $"• [{n.Category}] {n.Title} — {n.Message} ({n.Timestamp:HH:mm})",
                    FontSize = 11.5,
                    Foreground = Brushes.White,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 6)
                });
            }
        }
        UpdateNotificationBell();
        NotificationPopup.Visibility = Visibility.Visible;
    }

    private void ClearNotifications_Click(object sender, RoutedEventArgs e)
    {
        _state.Notifications.Clear();
        NotificationListPanel.Children.Clear();
        NotificationListPanel.Children.Add(new TextBlock { Text = "All cleared.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
        UpdateNotificationBell();
    }

    private void UpdateNotificationBell()
    {
        int unread = _state.Notifications.Count(n => !n.IsRead);
        NotificationBellBtn.Content = unread > 0 ? $"🔔 {unread}" : "🔔";
    }

    public void ShowStartupSplash(bool isPreview = false)
    {
        if (!isPreview && (!_state.Config.Settings.StartupAnimationEnabled || _state.Config.Settings.ReducedMotion))
        {
            return;
        }
        StartupSubtitleText.Text = _state.Config.Settings.StartupSubtitle;
        StartupLogo.SetAnimated(_state.Config.Settings.AnimationsEnabled && !_state.Config.Settings.ReducedMotion);
        StartupSplashLayer.Opacity = 1;
        StartupSplashLayer.Visibility = Visibility.Visible;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1250) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var fade = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(260));
            fade.Completed += (_, _) =>
            {
                StartupSplashLayer.Visibility = Visibility.Collapsed;
                StartupLogo.SetAnimated(false);
            };
            StartupSplashLayer.BeginAnimation(OpacityProperty, fade);
        };
        timer.Start();
    }

    private void StartupSplash_Dismiss(object sender, MouseButtonEventArgs e)
    {
        StartupSplashLayer.Visibility = Visibility.Collapsed;
        StartupLogo.SetAnimated(false);
    }

    private void HideButton_Click(object sender, RoutedEventArgs e) => HideOverlay();
    private void ExitButton_Click(object sender, RoutedEventArgs e) => _exitAction();

    public void CleanupBeforeExit()
    {
        _clockTimer?.Stop();
        _state.Dispose();
        _state.Visualizer.Dispose();
        _state.Utilities.Dispose();
        _trayService?.Dispose();
        _hotkeyService?.Dispose();
        _backdropService.Dispose();
        _subclassHelper?.Dispose();
    }
}
