using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using PrismOverlay.App.Services;
using PrismOverlay.Core.Interfaces;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Composition;

namespace PrismOverlay.App.Controls;

public partial class SettingsCenterView : UserControl
{
    private static readonly (string Id, string Label, SettingsComplexityMode MinMode)[] Categories =
    [
        ("general", "1. General", SettingsComplexityMode.Basic),
        ("appearance", "2. Appearance & Startup", SettingsComplexityMode.Basic),
        ("themes", "3. Themes & Presets", SettingsComplexityMode.Basic),
        ("background", "4. Background (6 Modes)", SettingsComplexityMode.Basic),
        ("animations", "5. Animations", SettingsComplexityMode.Basic),
        ("widgets", "6. Widgets & Layout", SettingsComplexityMode.Basic),
        ("navigation", "7. Navigation & Pages", SettingsComplexityMode.Advanced),
        ("media", "8. Media & 15 Progress Bars", SettingsComplexityMode.Basic),
        ("productivity", "9. Productivity & Wellness", SettingsComplexityMode.Basic),
        ("reminders", "10. Notifications & Reminders", SettingsComplexityMode.Basic),
        ("system", "11. System Controls", SettingsComplexityMode.Advanced),
        ("utilities", "12. Personal Utilities", SettingsComplexityMode.Advanced),
        ("floating", "13. Floating Widgets", SettingsComplexityMode.Expert),
        ("privacy", "14. Privacy", SettingsComplexityMode.Basic),
        ("performance", "15. Performance", SettingsComplexityMode.Advanced),
        ("backup", "16. Backup & Restore", SettingsComplexityMode.Basic),
        ("diagnostics", "17. Diagnostics & About", SettingsComplexityMode.Basic)
    ];

    private DashboardStateService? _state;
    private IStartupService? _startup;
    private IOverlayBackdropService? _backdrop;
    private string _activeCategory = "general";
    private string _diagnosticsSummary = "";
    private string? _editSnapshotJson;
    private DispatcherTimer? _mediaPreviewTimer;

    public event EventHandler? CloseRequested;
    public event EventHandler? AppearanceChanged;
    public event EventHandler? LayoutChanged;
    public event EventHandler? PreviewStartupRequested;

    public SettingsCenterView()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) _mediaPreviewTimer?.Stop();
        };
    }

    public void Initialize(DashboardStateService state, IStartupService startup, IOverlayBackdropService backdrop, string diagnosticsSummary)
    {
        _state = state;
        _startup = startup;
        _backdrop = backdrop;
        _diagnosticsSummary = diagnosticsSummary;
        BuildCategoryButtons();
        RenderCategory(_activeCategory);
    }

    public void BeginEditingSession()
    {
        if (_state is null) return;
        _editSnapshotJson = JsonSerializer.Serialize(_state.Config.Settings);
    }

    public void UpdateDiagnostics(string summary)
    {
        _diagnosticsSummary = summary;
        if (_activeCategory == "diagnostics") RenderCategory("diagnostics");
    }

    private void BuildCategoryButtons()
    {
        if (_state is null) return;
        CategoryListPanel.Children.Clear();
        string filter = SearchBox.Text.Trim();
        var mode = _state.Config.Settings.ComplexityMode;

        foreach (var (id, label, minMode) in Categories)
        {
            if (minMode > mode && string.IsNullOrEmpty(filter)) continue;
            if (!string.IsNullOrEmpty(filter) && !label.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;

            var btn = new Button
            {
                Content = label,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 6, 10, 6),
                FontSize = 11.5,
                Style = id == _activeCategory
                    ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                    : (Style)Application.Current.FindResource("GlassButtonStyle"),
                Margin = new Thickness(0, 0, 0, 5)
            };
            btn.Click += (_, _) =>
            {
                _mediaPreviewTimer?.Stop();
                _activeCategory = id;
                BuildCategoryButtons();
                RenderCategory(id);
            };
            CategoryListPanel.Children.Add(btn);
        }
    }

    private void RenderCategory(string id)
    {
        if (_state is null) return;
        _mediaPreviewTimer?.Stop();
        ContentPanel.Children.Clear();
        var s = _state.Config.Settings;
        CategoryTitleText.Text = Categories.FirstOrDefault(c => c.Id == id).Label;

        switch (id)
        {
            case "general":
                AddToggle("Start automatically with Windows (silent tray)", s.StartWithWindows, v =>
                {
                    s.StartWithWindows = v;
                    _startup?.SetStartupEnabled(v, s.StartMinimizedInTray);
                    _state.Config.SaveSettings();
                });
                AddToggle("Start minimized in system tray", s.StartMinimizedInTray, v => { s.StartMinimizedInTray = v; _state.Config.SaveSettings(); });
                AddToggle("Hide overlay after launching app", s.HideAfterAppLaunch, v => { s.HideAfterAppLaunch = v; _state.Config.SaveSettings(); });
                AddToggle("Hide overlay after opening link", s.HideAfterLinkOpen, v => { s.HideAfterLinkOpen = v; _state.Config.SaveSettings(); });
                AddToggle("Show header greeting", s.ShowGreeting, v => { s.ShowGreeting = v; _state.Config.SaveSettings(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddToggle("Show utility dock", s.ShowDock, v => { s.ShowDock = v; _state.Config.SaveSettings(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                ContentPanel.Children.Add(new TextBlock
                {
                    Text = "Universal Shortcut: Ctrl + Alt + Space (Esc to dismiss)",
                    FontSize = 11.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)),
                    Margin = new Thickness(0, 6, 0, 0)
                });
                break;

            case "appearance":
                AddSlider("Glass Opacity", s.GlassOpacity * 100, 5, 60, v => { s.GlassOpacity = v / 100.0; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); RefreshAppearancePreview(); });
                AddSlider("Corner Radius", s.CornerRadius, 4, 34, v => { s.CornerRadius = v; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); RefreshAppearancePreview(); });
                AddSlider("Tile Spacing", s.TileSpacing, 4, 28, v => { s.TileSpacing = v; _state.Config.SaveSettingsDebounced(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddAccentRow("Primary Accent", ["#38BDF8", "#A855F7", "#10B981", "#F43F5E", "#FF385C"], hex =>
                {
                    s.PrimaryAccentHex = hex;
                    _state.Config.SaveSettings();
                    AppearanceChanged?.Invoke(this, EventArgs.Empty);
                    RefreshAppearancePreview();
                });

                // Live Appearance Preview directly below controls
                AddSectionLabel("LIVE APPEARANCE PREVIEW");
                var appPreviewHost = new Border
                {
                    Name = "AppearancePreviewCard",
                    CornerRadius = new CornerRadius(s.CornerRadius),
                    Background = new SolidColorBrush(Color.FromArgb((byte)(s.GlassOpacity * 255), 255, 255, 255)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 14)
                };
                var appStack = new StackPanel();
                appStack.Children.Add(new TextBlock { Text = "Sample Glass Tile", FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 6) });
                appStack.Children.Add(new ProgressBar { Value = 68, Maximum = 100, Height = 6, Foreground = (Brush)Application.Current.FindResource("AccentBrush"), Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 0, 8) });
                appStack.Children.Add(new Button { Content = "Sample Button", Style = (Style)Application.Current.FindResource("AccentPillButtonStyle"), HorizontalAlignment = HorizontalAlignment.Left });
                appPreviewHost.Child = appStack;
                ContentPanel.Children.Add(appPreviewHost);

                // Startup Experience & Preview
                AddSectionLabel("STARTUP EXPERIENCE");
                AddToggle("Show animated Aether startup on cold launch", s.StartupAnimationEnabled, v => { s.StartupAnimationEnabled = v; _state.Config.SaveSettings(); });
                var startupPreviewBox = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(Color.FromRgb(16, 9, 14)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(85, 12, 36)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                var spRow = new StackPanel { Orientation = Orientation.Horizontal };
                var miniLogo = new AetherLogoControl { Width = 64, Height = 64 };
                miniLogo.SetAnimated(s.AnimationsEnabled && !s.ReducedMotion);
                spRow.Children.Add(miniLogo);
                var spTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
                spTxt.Children.Add(new TextBlock { Text = "A E T H E R", FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(255, 214, 220)) });
                spTxt.Children.Add(new TextBlock { Text = s.StartupSubtitle, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)) });
                spRow.Children.Add(spTxt);
                startupPreviewBox.Child = spRow;
                ContentPanel.Children.Add(startupPreviewBox);
                AddActionButton("Preview Startup Animation", () => PreviewStartupRequested?.Invoke(this, EventArgs.Empty));
                break;

            case "themes":
                var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                foreach (ThemeKind tk in Enum.GetValues<ThemeKind>())
                {
                    var btn = new Button
                    {
                        Content = tk.ToString(),
                        Style = s.Theme == tk
                            ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                            : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 6, 6)
                    };
                    btn.Click += (_, _) =>
                    {
                        s.Theme = tk;
                        _state.Config.SaveSettings();
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                        RenderCategory("themes");
                    };
                    row.Children.Add(btn);
                }
                ContentPanel.Children.Add(row);

                // Theme miniature preview cards
                AddSectionLabel("THEME PREVIEW");
                var themePreviewGrid = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                foreach (var (name, bg, accent) in new[]
                {
                    ("Liquid Glass", Color.FromArgb(40, 255, 255, 255), Color.FromRgb(56, 189, 248)),
                    ("Fluent Acrylic", Color.FromArgb(70, 24, 24, 27), Color.FromRgb(96, 165, 250)),
                    ("Minimal Frosted", Color.FromArgb(32, 255, 255, 255), Color.FromRgb(226, 232, 240)),
                    ("Futuristic", Color.FromArgb(90, 10, 15, 35), Color.FromRgb(34, 211, 238))
                })
                {
                    themePreviewGrid.Children.Add(new Border
                    {
                        Width = 135,
                        Height = 46,
                        CornerRadius = new CornerRadius(10),
                        Background = new SolidColorBrush(bg),
                        BorderBrush = new SolidColorBrush(accent),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(8),
                        Margin = new Thickness(0, 0, 6, 6),
                        Child = new TextBlock { Text = name, FontSize = 11, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center }
                    });
                }
                ContentPanel.Children.Add(themePreviewGrid);
                AddActionButton("Save Current as Custom Preset", () =>
                {
                    _state.Config.CustomThemes.Add(new CustomThemePreset
                    {
                        Name = $"Preset {_state.Config.CustomThemes.Count + 1}",
                        BaseTheme = s.Theme,
                        PrimaryAccentHex = s.PrimaryAccentHex,
                        GlassOpacity = s.GlassOpacity,
                        CornerRadius = s.CornerRadius,
                        TintColorHex = s.TintColorHex,
                        TintOpacity = s.TintOpacity
                    });
                    _state.Config.SaveCustomThemes();
                    RenderCategory("themes");
                });
                break;

            case "background":
                var bgWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                foreach (BackgroundMode bm in Enum.GetValues<BackgroundMode>())
                {
                    var btn = new Button
                    {
                        Content = bm.ToString(),
                        Style = s.BackgroundMode == bm
                            ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                            : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 6, 6)
                    };
                    btn.Click += (_, _) =>
                    {
                        s.BackgroundMode = bm;
                        _state.Config.SaveSettings();
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                        RenderCategory("background");
                    };
                    bgWrap.Children.Add(btn);
                }
                ContentPanel.Children.Add(bgWrap);
                AddSlider("Live Blur Radius", s.LiveBlurIntensity * 100, 0, 100, v => { s.LiveBlurIntensity = v / 100.0; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Background Dimming", s.BackgroundDimming * 100, 0, 85, v => { s.BackgroundDimming = v / 100.0; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Tint Opacity", s.TintOpacity * 100, 0, 90, v => { s.TintOpacity = v / 100.0; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddActionButton("Select Custom Background Image...", () =>
                {
                    var dlg = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.webp;*.bmp" };
                    if (dlg.ShowDialog() == true)
                    {
                        s.CustomImagePath = dlg.FileName;
                        if (s.BackgroundMode == BackgroundMode.LiveApplicationBlur) s.BackgroundMode = BackgroundMode.CustomImage;
                        _state.Config.SaveSettings();
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                        RenderCategory("background");
                    }
                });
                AddSectionLabel("BACKGROUND MODE PREVIEW");
                ContentPanel.Children.Add(new Border
                {
                    Height = 56,
                    CornerRadius = new CornerRadius(12),
                    Background = s.BackgroundMode == BackgroundMode.GradientBackground
                        ? new LinearGradientBrush(DesktopAcrylicBackdropService.ParseHexColor(s.GradientStartHex, Color.FromRgb(15, 23, 42)), DesktopAcrylicBackdropService.ParseHexColor(s.GradientEndHex, Color.FromRgb(30, 58, 138)), 45)
                        : new SolidColorBrush(Color.FromArgb(80, 15, 23, 42)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(10),
                    Child = new TextBlock { Text = $"Active: {s.BackgroundMode} • Blur {(int)(s.LiveBlurIntensity * 100)}% • Dim {(int)(s.BackgroundDimming * 100)}%", FontSize = 11.5, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center }
                });
                break;

            case "media":
                ContentPanel.Children.Add(new TextBlock { Text = "15 Media Progress Bar Styles:", FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 6) });
                var styleWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                foreach (MediaProgressBarStyle st in Enum.GetValues<MediaProgressBarStyle>())
                {
                    var btn = new Button
                    {
                        Content = st.ToString(),
                        Padding = new Thickness(8, 4, 8, 4),
                        FontSize = 11,
                        Style = s.ProgressBar.Style == st
                            ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                            : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 5, 5)
                    };
                    btn.Click += (_, _) =>
                    {
                        s.ProgressBar.Style = st;
                        _state.Config.SaveSettings();
                        RenderCategory("media");
                    };
                    styleWrap.Children.Add(btn);
                }
                ContentPanel.Children.Add(styleWrap);

                // Animated Interactive Progress Bar Preview directly below styles
                AddSectionLabel("ANIMATED PROGRESS BAR PREVIEW (SAMPLE TRACK)");
                var previewBar = new CreativeMediaProgressBar();
                double sampleFrac = 0.35;
                bool samplePlaying = true;
                var previewCard = new Border
                {
                    CornerRadius = new CornerRadius(12),
                    Background = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
                    Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                var pStack = new StackPanel();
                previewBar.SeekRequested += (_, f) =>
                {
                    sampleFrac = f;
                    previewBar.UpdateState(sampleFrac, TimeSpan.FromSeconds(180 * sampleFrac), TimeSpan.FromSeconds(180), samplePlaying, true, s.ProgressBar);
                };
                pStack.Children.Add(previewBar);
                var pBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
                var playToggle = new Button { Content = "⏸ Pause Preview", Style = (Style)Application.Current.FindResource("GlassButtonStyle"), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 0) };
                playToggle.Click += (_, _) => { samplePlaying = !samplePlaying; playToggle.Content = samplePlaying ? "⏸ Pause Preview" : "▶ Play Preview"; };
                var replayBtn = new Button { Content = "↻ Replay", Style = (Style)Application.Current.FindResource("GlassButtonStyle"), Padding = new Thickness(8, 3, 8, 3) };
                replayBtn.Click += (_, _) => { sampleFrac = 0.0; samplePlaying = true; playToggle.Content = "⏸ Pause Preview"; };
                pBtns.Children.Add(playToggle);
                pBtns.Children.Add(replayBtn);
                pStack.Children.Add(pBtns);
                previewCard.Child = pStack;
                ContentPanel.Children.Add(previewCard);

                _mediaPreviewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
                _mediaPreviewTimer.Tick += (_, _) =>
                {
                    if (samplePlaying) sampleFrac = (sampleFrac + 0.008) % 1.0;
                    previewBar.UpdateState(sampleFrac, TimeSpan.FromSeconds(180 * sampleFrac), TimeSpan.FromSeconds(180), samplePlaying, true, s.ProgressBar);
                };
                _mediaPreviewTimer.Start();
                previewBar.UpdateState(sampleFrac, TimeSpan.FromSeconds(180 * sampleFrac), TimeSpan.FromSeconds(180), samplePlaying, true, s.ProgressBar);

                AddSlider("Track Thickness", s.ProgressBar.TrackThickness, 2, 16, v => { s.ProgressBar.TrackThickness = v; _state.Config.SaveSettingsDebounced(); });
                AddSlider("Animation Speed", s.ProgressBar.AnimationSpeed * 100, 20, 250, v => { s.ProgressBar.AnimationSpeed = v / 100.0; _state.Config.SaveSettingsDebounced(); });
                break;

            case "productivity":
                AddSectionLabel("HYDRATION SETTINGS");
                AddSlider("Daily Goal (ml)", s.Hydration.DailyGoalMl, 500, 5000, v => { s.Hydration.DailyGoalMl = (int)v; _state.Config.SaveSettingsDebounced(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Glass Capacity (ml)", s.Hydration.GlassCapacityMl, 100, 600, v => { s.Hydration.GlassCapacityMl = (int)v; _state.Config.SaveSettingsDebounced(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Sip Size (ml)", s.Hydration.SipSizeMl, 10, 100, v => { s.Hydration.SipSizeMl = (int)v; _state.Config.SaveSettingsDebounced(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddToggle("Bubble Effects", s.Hydration.BubbleEffects, v => { s.Hydration.BubbleEffects = v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });

                AddSectionLabel("MEDICINE REMINDER SETTINGS");
                AddToggle("Enable Medicine Reminders", s.Medicine.Enabled, v => { s.Medicine.Enabled = v; _state.Config.SaveSettings(); });
                AddToggle("Hide Taken Medicines", s.Medicine.HideTakenMedicines, v => { s.Medicine.HideTakenMedicines = v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddActionButton("Export Medicine History (CSV)...", () =>
                {
                    var dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "aether_medicine_history.csv" };
                    if (dlg.ShowDialog() == true) _state.WellnessRepo.ExportMedicineHistoryCsv(dlg.FileName);
                });
                break;

            case "reminders":
                AddToggle("Floating reminder pop-ups over active apps", s.FloatingReminderPopupsEnabled, v => { s.FloatingReminderPopupsEnabled = v; _state.Config.SaveSettings(); });
                AddToggle("Follow-up prompt after dismissing task reminder", s.ReminderFollowUpPromptEnabled, v => { s.ReminderFollowUpPromptEnabled = v; _state.Config.SaveSettings(); });
                AddSlider("Default Snooze (minutes)", s.Medicine.SnoozeMinutes, 5, 60, v => { s.Medicine.SnoozeMinutes = (int)v; _state.Config.SaveSettingsDebounced(); });
                AddSectionLabel("REMINDER POPUP PREVIEW");
                ContentPanel.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(Color.FromArgb(70, 15, 23, 42)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(10),
                    Child = new TextBlock { Text = "🔔 Sample Reminder • Due Now  [Done]  [Snooze]  [Reschedule]", FontSize = 11.5, Foreground = Brushes.White }
                });
                break;

            case "animations":
                AddToggle("Enable Animations", s.AnimationsEnabled, v => { s.AnimationsEnabled = v; _state.Config.SaveSettings(); });
                AddToggle("Reduced Motion Mode", s.ReducedMotion, v => { s.ReducedMotion = v; _state.Config.SaveSettings(); });
                AddSlider("Transition Duration (ms)", s.TransitionDurationMs, 80, 400, v => { s.TransitionDurationMs = (int)v; _state.Config.SaveSettingsDebounced(); });
                AddSectionLabel("ANIMATION PREVIEW");
                var animBtn = new Button { Content = "Click to Replay Spring Effect", Style = (Style)Application.Current.FindResource("AccentPillButtonStyle"), RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(1, 1) };
                animBtn.Click += (_, _) =>
                {
                    var sc = (ScaleTransform)animBtn.RenderTransform;
                    var a = new DoubleAnimation(1.0, 1.09, TimeSpan.FromMilliseconds(140)) { AutoReverse = true, EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut } };
                    sc.BeginAnimation(ScaleTransform.ScaleXProperty, a);
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, a);
                };
                ContentPanel.Children.Add(animBtn);
                break;

            case "widgets":
                AddActionButton("Restore 20 Default Overview Widgets", () => { _state.Config.ResetOverviewTo20Defaults(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                break;

            case "navigation":
                AddToggle("Two-Finger Horizontal Touchpad Swipe", s.TwoFingerSwipeEnabled, v => { s.TwoFingerSwipeEnabled = v; _state.Config.SaveSettings(); });
                AddToggle("Smooth Inertial Vertical Scrolling", s.SmoothInertialScroll, v => { s.SmoothInertialScroll = v; _state.Config.SaveSettings(); });
                break;

            case "performance":
                var perfWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                foreach (PerformanceMode pm in Enum.GetValues<PerformanceMode>())
                {
                    var btn = new Button
                    {
                        Content = pm.ToString(),
                        Style = s.PerformanceMode == pm ? (Style)Application.Current.FindResource("AccentPillButtonStyle") : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 6, 6)
                    };
                    btn.Click += (_, _) => { s.PerformanceMode = pm; _state.Config.SaveSettings(); AppearanceChanged?.Invoke(this, EventArgs.Empty); RenderCategory("performance"); };
                    perfWrap.Children.Add(btn);
                }
                ContentPanel.Children.Add(perfWrap);
                AddToggle("Automatic Adaptive Optimization", s.AdaptiveOptimizationEnabled, v => { s.AdaptiveOptimizationEnabled = v; _state.Config.SaveSettings(); });
                break;

            case "privacy":
                AddToggle("Monitor Clipboard History", s.ClipboardMonitoringEnabled, v => { s.ClipboardMonitoringEnabled = v; _state.Config.SaveSettings(); });
                AddToggle("Opt-in Screen Time Tracking", s.ScreenTimeMonitoringEnabled, v => { s.ScreenTimeMonitoringEnabled = v; _state.Config.SaveSettings(); });
                break;

            case "backup":
                AddActionButton("Export Complete Backup (JSON)...", () =>
                {
                    var dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = $"Aether_Backup_{DateTime.Now:yyyyMMdd}.json" };
                    if (dlg.ShowDialog() == true) _state.Config.ExportBackupToFile(dlg.FileName);
                });
                AddActionButton("Reset All Settings (Preserves Personal Data)", () =>
                {
                    _state.Config.ResetAllSettingsKeepData();
                    AppearanceChanged?.Invoke(this, EventArgs.Empty);
                    LayoutChanged?.Invoke(this, EventArgs.Empty);
                });
                break;

            case "diagnostics":
                ContentPanel.Children.Add(new TextBlock
                {
                    Text = $"{_diagnosticsSummary}\nDatabase: {_state.Repo.DatabasePath}\nOS: {Environment.OSVersion}",
                    FontSize = 11.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 19
                });
                break;

            default:
                ContentPanel.Children.Add(new TextBlock
                {
                    Text = $"All {CategoryTitleText.Text} options are persisted locally in SQLite and synchronized across pages and floating widgets.",
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                    TextWrapping = TextWrapping.Wrap
                });
                break;
        }
    }

    private void RefreshAppearancePreview()
    {
        if (_state is null) return;
        foreach (var child in ContentPanel.Children)
        {
            if (child is Border b && b.Name == "AppearancePreviewCard")
            {
                var s = _state.Config.Settings;
                b.CornerRadius = new CornerRadius(s.CornerRadius);
                b.Background = new SolidColorBrush(Color.FromArgb((byte)(s.GlassOpacity * 255), 255, 255, 255));
            }
        }
    }

    private void AddSectionLabel(string text) =>
        ContentPanel.Children.Add(new TextBlock { Text = text, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)), Margin = new Thickness(0, 6, 0, 6) });

    private void AddToggle(string label, bool initial, Action<bool> onChange)
    {
        var cb = new CheckBox { Content = label, IsChecked = initial, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 8) };
        cb.Checked += (_, _) => onChange(true);
        cb.Unchecked += (_, _) => onChange(false);
        ContentPanel.Children.Add(cb);
    }

    private void AddSlider(string label, double initial, double min, double max, Action<double> onChange)
    {
        var txt = new TextBlock { Text = $"{label}: {(int)initial}", FontSize = 11.5, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) };
        var sl = new Slider { Minimum = min, Maximum = max, Value = initial, Style = (Style)Application.Current.FindResource("SpatialSliderStyle"), Margin = new Thickness(0, 0, 0, 10) };
        sl.ValueChanged += (_, _) => { txt.Text = $"{label}: {(int)sl.Value}"; onChange(sl.Value); };
        ContentPanel.Children.Add(txt);
        ContentPanel.Children.Add(sl);
    }

    private void AddAccentRow(string label, string[] colors, Action<string> onPick)
    {
        ContentPanel.Children.Add(new TextBlock { Text = label, FontSize = 11.5, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
        var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        foreach (string hex in colors)
        {
            var btn = new Button { Content = hex, Padding = new Thickness(8, 4, 8, 4), FontSize = 11, Style = (Style)Application.Current.FindResource("GlassButtonStyle"), Margin = new Thickness(0, 0, 5, 5) };
            btn.Click += (_, _) => onPick(hex);
            wrap.Children.Add(btn);
        }
        ContentPanel.Children.Add(wrap);
    }

    private void AddActionButton(string label, Action onClick)
    {
        var btn = new Button { Content = label, Style = (Style)Application.Current.FindResource("GlassButtonStyle"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) };
        btn.Click += (_, _) => onClick();
        ContentPanel.Children.Add(btn);
    }

    private void Complexity_Click(object sender, RoutedEventArgs e)
    {
        if (_state is null || sender is not Button btn || btn.Tag is not string tag) return;
        _state.Config.Settings.ComplexityMode = Enum.Parse<SettingsComplexityMode>(tag);
        _state.Config.SaveSettings();
        var active = (Style)Application.Current.FindResource("AccentPillButtonStyle");
        var glass = (Style)Application.Current.FindResource("GlassButtonStyle");
        ModeBasicBtn.Style = tag == "Basic" ? active : glass;
        ModeAdvBtn.Style = tag == "Advanced" ? active : glass;
        ModeExpBtn.Style = tag == "Expert" ? active : glass;
        BuildCategoryButtons();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        _state?.Config.SaveSettings();
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (_state is not null && !string.IsNullOrEmpty(_editSnapshotJson))
        {
            var restored = JsonSerializer.Deserialize<AppSettingsModel>(_editSnapshotJson);
            if (restored is not null)
            {
                _state.Config.ReplaceSettings(restored);
                AppearanceChanged?.Invoke(this, EventArgs.Empty);
                LayoutChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => BuildCategoryButtons();
    private void Close_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke(this, EventArgs.Empty);
}
