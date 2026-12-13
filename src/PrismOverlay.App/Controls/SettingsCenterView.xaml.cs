using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using PrismOverlay.App.Services;
using PrismOverlay.Core.Interfaces;
using PrismOverlay.Core.Models;
using PrismOverlay.Core.Services;

namespace PrismOverlay.App.Controls;

public partial class SettingsCenterView : UserControl
{
    private static readonly (string Id, string Label, SettingsComplexityMode MinMode)[] Categories =
    [
        ("general", "1. General", SettingsComplexityMode.Basic),
        ("appearance", "2. Appearance", SettingsComplexityMode.Basic),
        ("themes", "3. Themes & Presets", SettingsComplexityMode.Basic),
        ("background", "4. Background (6 Modes)", SettingsComplexityMode.Basic),
        ("animations", "5. Animations", SettingsComplexityMode.Basic),
        ("widgets", "6. Widgets & Layout", SettingsComplexityMode.Basic),
        ("navigation", "7. Navigation & Pages", SettingsComplexityMode.Advanced),
        ("media", "8. Media & 15 Progress Bars", SettingsComplexityMode.Basic),
        ("productivity", "9. Productivity", SettingsComplexityMode.Advanced),
        ("system", "10. System & Controls", SettingsComplexityMode.Advanced),
        ("utilities", "11. Personal Utilities", SettingsComplexityMode.Advanced),
        ("floating", "12. Floating Widgets", SettingsComplexityMode.Expert),
        ("privacy", "13. Privacy & Permissions", SettingsComplexityMode.Basic),
        ("performance", "14. Performance", SettingsComplexityMode.Advanced),
        ("shortcuts", "15. Keyboard Shortcuts", SettingsComplexityMode.Basic),
        ("notifications", "16. Notifications", SettingsComplexityMode.Advanced),
        ("backup", "17. Backup & Restore", SettingsComplexityMode.Basic),
        ("diagnostics", "18. Diagnostics & About", SettingsComplexityMode.Basic)
    ];

    private DashboardStateService? _state;
    private IStartupService? _startup;
    private IOverlayBackdropService? _backdrop;
    private string _activeCategory = "general";
    private string _diagnosticsSummary = "";

    public event EventHandler? CloseRequested;
    public event EventHandler? AppearanceChanged;
    public event EventHandler? LayoutChanged;

    public SettingsCenterView()
    {
        InitializeComponent();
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
                Style = id == _activeCategory
                    ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                    : (Style)Application.Current.FindResource("GlassButtonStyle"),
                Margin = new Thickness(0, 0, 0, 6)
            };
            btn.Click += (_, _) =>
            {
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
                AddToggle("Hide overlay after launching application", s.HideAfterAppLaunch, v => { s.HideAfterAppLaunch = v; _state.Config.SaveSettings(); });
                AddToggle("Hide overlay after opening website link", s.HideAfterLinkOpen, v => { s.HideAfterLinkOpen = v; _state.Config.SaveSettings(); });
                AddToggle("Show header greeting", s.ShowGreeting, v => { s.ShowGreeting = v; _state.Config.SaveSettings(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddToggle("Show utility dock", s.ShowDock, v => { s.ShowDock = v; _state.Config.SaveSettings(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                break;

            case "appearance":
                // Live Preview Card right inside Appearance Settings
                var preview = new Border
                {
                    Style = (Style)Application.Current.FindResource("GlassTileStyle"),
                    Height = 68,
                    Margin = new Thickness(0, 0, 0, 14),
                    Child = new TextBlock { Text = "Live Glass Preview — adjusts opacity, radius, spacing & accent immediately", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center }
                };
                ContentPanel.Children.Add(preview);

                AddSlider("Glass Opacity", s.GlassOpacity * 100, 5, 60, v => { s.GlassOpacity = v / 100.0; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Corner Radius", s.CornerRadius, 4, 34, v => { s.CornerRadius = v; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Tile Spacing", s.TileSpacing, 4, 28, v => { s.TileSpacing = v; _state.Config.SaveSettingsDebounced(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Outer Margin", s.OuterMargin, 8, 48, v => { s.OuterMargin = v; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddAccentRow("Primary Accent", ["#38BDF8", "#A855F7", "#10B981", "#F43F5E", "#F59E0B"], hex =>
                {
                    s.PrimaryAccentHex = hex;
                    _state.Config.SaveSettings();
                    AppearanceChanged?.Invoke(this, EventArgs.Empty);
                });
                break;

            case "themes":
                var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
                foreach (ThemeKind tk in Enum.GetValues<ThemeKind>())
                {
                    var btn = new Button
                    {
                        Content = tk.ToString(),
                        Style = s.Theme == tk
                            ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                            : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 8, 8)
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
                AddActionButton("Save Current as Custom Theme Preset", () =>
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
                foreach (var p in _state.Config.CustomThemes)
                {
                    AddActionButton($"Apply Preset: {p.Name} ({p.BaseTheme})", () =>
                    {
                        s.Theme = p.BaseTheme;
                        s.PrimaryAccentHex = p.PrimaryAccentHex;
                        s.GlassOpacity = p.GlassOpacity;
                        s.CornerRadius = p.CornerRadius;
                        s.TintColorHex = p.TintColorHex;
                        s.TintOpacity = p.TintOpacity;
                        _state.Config.SaveSettings();
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                    });
                }
                break;

            case "background":
                var bgWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
                foreach (BackgroundMode bm in Enum.GetValues<BackgroundMode>())
                {
                    var btn = new Button
                    {
                        Content = bm.ToString(),
                        Style = s.BackgroundMode == bm
                            ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                            : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 8, 8)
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
                AddSlider("Hybrid Image Opacity", s.HybridImageOpacity * 100, 5, 90, v => { s.HybridImageOpacity = v / 100.0; _state.Config.SaveSettingsDebounced(); AppearanceChanged?.Invoke(this, EventArgs.Empty); });
                AddActionButton("Select Custom Background Image...", () =>
                {
                    var dlg = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.webp;*.bmp" };
                    if (dlg.ShowDialog() == true)
                    {
                        s.CustomImagePath = dlg.FileName;
                        if (s.BackgroundMode == BackgroundMode.LiveApplicationBlur) s.BackgroundMode = BackgroundMode.CustomImage;
                        _state.Config.SaveSettings();
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                    }
                });
                break;

            case "animations":
                AddToggle("Enable Animations", s.AnimationsEnabled, v => { s.AnimationsEnabled = v; _state.Config.SaveSettings(); });
                AddToggle("Reduced Motion Mode", s.ReducedMotion, v => { s.ReducedMotion = v; _state.Config.SaveSettings(); });
                AddToggle("Hover & Glow Effects", s.GlowEffectsEnabled, v => { s.GlowEffectsEnabled = v; _state.Config.SaveSettings(); });
                AddSlider("Transition Duration (ms)", s.TransitionDurationMs, 80, 400, v => { s.TransitionDurationMs = (int)v; _state.Config.SaveSettings(); });
                break;

            case "widgets":
                AddActionButton("Restore 20 Default Overview Widgets", () =>
                {
                    _state.Config.ResetOverviewTo20Defaults();
                    LayoutChanged?.Invoke(this, EventArgs.Empty);
                });
                break;

            case "media":
                ContentPanel.Children.Add(new TextBlock { Text = "Select Media Progress Bar Style (15 Styles):", FontSize = 13, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 8) });
                var styleWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
                foreach (MediaProgressBarStyle st in Enum.GetValues<MediaProgressBarStyle>())
                {
                    var btn = new Button
                    {
                        Content = st.ToString(),
                        Style = s.ProgressBar.Style == st
                            ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                            : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 6, 6)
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
                AddSlider("Track Thickness", s.ProgressBar.TrackThickness, 2, 16, v => { s.ProgressBar.TrackThickness = v; _state.Config.SaveSettings(); });
                AddSlider("Animation Speed", s.ProgressBar.AnimationSpeed * 100, 20, 250, v => { s.ProgressBar.AnimationSpeed = v / 100.0; _state.Config.SaveSettings(); });
                AddToggle("Show Elapsed & Total Timestamps", s.ProgressBar.ShowTimestamps, v => { s.ProgressBar.ShowTimestamps = v; _state.Config.SaveSettings(); });
                AddToggle("Show Playback Percentage", s.ProgressBar.ShowPercentage, v => { s.ProgressBar.ShowPercentage = v; _state.Config.SaveSettings(); });
                break;

            case "privacy":
                AddToggle("Monitor Clipboard History", s.ClipboardMonitoringEnabled, v => { s.ClipboardMonitoringEnabled = v; _state.Config.SaveSettings(); });
                AddToggle("Opt-in Screen Time Tracking (foreground app names only)", s.ScreenTimeMonitoringEnabled, v => { s.ScreenTimeMonitoringEnabled = v; _state.Config.SaveSettings(); });
                AddActionButton("Clear Clipboard History", () => { _state.ClipboardHistory.Clear(); _state.NotifyDataChanged(); });
                break;

            case "navigation":
                AddToggle("Two-Finger Horizontal Touchpad Swipe", s.TwoFingerSwipeEnabled, v => { s.TwoFingerSwipeEnabled = v; _state.Config.SaveSettings(); });
                AddToggle("Natural Swipe Direction", s.NaturalSwipeDirection, v => { s.NaturalSwipeDirection = v; _state.Config.SaveSettings(); });
                AddToggle("Smooth Inertial Vertical Scrolling", s.SmoothInertialScroll, v => { s.SmoothInertialScroll = v; _state.Config.SaveSettings(); });
                ContentPanel.Children.Add(new TextBlock { Text = "Scrollbar Visibility:", FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 6, 0, 6) });
                var sbWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                foreach (ScrollbarVisibilityMode sm in Enum.GetValues<ScrollbarVisibilityMode>())
                {
                    var btn = new Button
                    {
                        Content = sm.ToString(),
                        Style = s.ScrollbarMode == sm
                            ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                            : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 6, 6)
                    };
                    btn.Click += (_, _) =>
                    {
                        s.ScrollbarMode = sm;
                        _state.Config.SaveSettings();
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                        RenderCategory("navigation");
                    };
                    sbWrap.Children.Add(btn);
                }
                ContentPanel.Children.Add(sbWrap);
                break;

            case "productivity":
                AddSlider("Pomodoro Focus Minutes", s.PomodoroMinutes, 5, 90, v => { s.PomodoroMinutes = (int)v; _state.Config.SaveSettings(); });
                AddToggle("Show Completed Tasks", s.ShowCompletedTasks, v => { s.ShowCompletedTasks = v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });

                ContentPanel.Children.Add(new TextBlock { Text = "HYDRATION TRACKER SETTINGS", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)), Margin = new Thickness(0, 8, 0, 8) });
                AddSlider("Daily Hydration Goal (ml)", s.Hydration.DailyGoalMl, 500, 5000, v => { s.Hydration.DailyGoalMl = (int)v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Glass Capacity (ml)", s.Hydration.GlassCapacityMl, 100, 600, v => { s.Hydration.GlassCapacityMl = (int)v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Sip Size (ml)", s.Hydration.SipSizeMl, 10, 100, v => { s.Hydration.SipSizeMl = (int)v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddSlider("Bottle Capacity (ml)", s.Hydration.BottleCapacityMl, 250, 1500, v => { s.Hydration.BottleCapacityMl = (int)v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddToggle("Water Bubble Effects", s.Hydration.BubbleEffects, v => { s.Hydration.BubbleEffects = v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });

                ContentPanel.Children.Add(new TextBlock { Text = "MEDICINE REMINDER SETTINGS", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)), Margin = new Thickness(0, 10, 0, 8) });
                AddToggle("Enable Medicine Reminders", s.Medicine.Enabled, v => { s.Medicine.Enabled = v; _state.Config.SaveSettings(); });
                AddToggle("Show Dosage Info", s.Medicine.ShowDosage, v => { s.Medicine.ShowDosage = v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddToggle("Hide Taken Medicines", s.Medicine.HideTakenMedicines, v => { s.Medicine.HideTakenMedicines = v; _state.Config.SaveSettings(); LayoutChanged?.Invoke(this, EventArgs.Empty); });
                AddActionButton("Export Medicine History (CSV)...", () =>
                {
                    var dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "aether_medicine_history.csv" };
                    if (dlg.ShowDialog() == true) _state.WellnessRepo.ExportMedicineHistoryCsv(dlg.FileName);
                });
                AddActionButton("Clear Medicine History", () =>
                {
                    if (MessageBox.Show("Clear all logged medicine intake history?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        _state.WellnessRepo.ClearMedicineHistory();
                        _state.TodayMedicineLogs.Clear();
                        LayoutChanged?.Invoke(this, EventArgs.Empty);
                    }
                });
                break;

            case "performance":
                ContentPanel.Children.Add(new TextBlock { Text = "Performance Profile:", FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 8) });
                var perfWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
                foreach (PerformanceMode pm in Enum.GetValues<PerformanceMode>())
                {
                    var btn = new Button
                    {
                        Content = pm.ToString(),
                        Style = s.PerformanceMode == pm
                            ? (Style)Application.Current.FindResource("AccentPillButtonStyle")
                            : (Style)Application.Current.FindResource("GlassButtonStyle"),
                        Margin = new Thickness(0, 0, 6, 6)
                    };
                    btn.Click += (_, _) =>
                    {
                        s.PerformanceMode = pm;
                        if (pm == PerformanceMode.UltraLightweight) s.AnimationsEnabled = false;
                        else if (pm == PerformanceMode.Balanced) s.AnimationsEnabled = true;
                        _state.Config.SaveSettings();
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                        RenderCategory("performance");
                    };
                    perfWrap.Children.Add(btn);
                }
                ContentPanel.Children.Add(perfWrap);
                AddToggle("Automatic Adaptive Optimization", s.AdaptiveOptimizationEnabled, v => { s.AdaptiveOptimizationEnabled = v; _state.Config.SaveSettings(); });
                break;

            case "backup":
                AddActionButton("Export Complete Backup (JSON)...", () =>
                {
                    var dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = $"PrismOverlay_Backup_{DateTime.Now:yyyyMMdd}.json" };
                    if (dlg.ShowDialog() == true) _state.Config.ExportBackupToFile(dlg.FileName);
                });
                AddActionButton("Import Settings / Layout Backup...", () =>
                {
                    var dlg = new OpenFileDialog { Filter = "JSON|*.json" };
                    if (dlg.ShowDialog() == true && _state.Config.ImportSettingsFromFile(dlg.FileName))
                    {
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                        LayoutChanged?.Invoke(this, EventArgs.Empty);
                    }
                });
                AddActionButton("Reset All Settings (Preserves Tasks & Notes)", () =>
                {
                    if (MessageBox.Show("Reset all appearance & app settings to defaults? Tasks, notes, and water history will NOT be deleted.", "Confirm Reset", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        _state.Config.ResetAllSettingsKeepData();
                        AppearanceChanged?.Invoke(this, EventArgs.Empty);
                        LayoutChanged?.Invoke(this, EventArgs.Empty);
                    }
                });
                break;

            case "diagnostics":
                ContentPanel.Children.Add(new TextBlock
                {
                    Text = $"{_diagnosticsSummary}\nDatabase: {_state.Repo.DatabasePath}\nOS: {Environment.OSVersion}",
                    FontSize = 12.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 20
                });
                break;

            default:
                ContentPanel.Children.Add(new TextBlock
                {
                    Text = $"Settings for {CategoryTitleText.Text} are persisted automatically in SQLite and synchronized across all pages and floating widgets.",
                    FontSize = 12.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                    TextWrapping = TextWrapping.Wrap
                });
                break;
        }
    }

    private void AddToggle(string label, bool initial, Action<bool> onChange)
    {
        var cb = new CheckBox { Content = label, IsChecked = initial, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 10) };
        cb.Checked += (_, _) => onChange(true);
        cb.Unchecked += (_, _) => onChange(false);
        ContentPanel.Children.Add(cb);
    }

    private void AddSlider(string label, double initial, double min, double max, Action<double> onChange)
    {
        var txt = new TextBlock { Text = $"{label}: {(int)initial}", FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) };
        var sl = new Slider { Minimum = min, Maximum = max, Value = initial, Style = (Style)Application.Current.FindResource("SpatialSliderStyle"), Margin = new Thickness(0, 0, 0, 12) };
        sl.ValueChanged += (_, _) => { txt.Text = $"{label}: {(int)sl.Value}"; onChange(sl.Value); };
        ContentPanel.Children.Add(txt);
        ContentPanel.Children.Add(sl);
    }

    private void AddAccentRow(string label, string[] colors, Action<string> onPick)
    {
        ContentPanel.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 6) });
        var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        foreach (string hex in colors)
        {
            var btn = new Button { Content = hex, Style = (Style)Application.Current.FindResource("GlassButtonStyle"), Margin = new Thickness(0, 0, 6, 6) };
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

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => BuildCategoryButtons();
    private void Close_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke(this, EventArgs.Empty);
}
