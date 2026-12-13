namespace PrismOverlay.Core.Models;

public enum SettingsComplexityMode { Basic, Advanced, Expert }

public enum ThemeKind { LiquidGlass, FluentAcrylic, MinimalFrosted, Futuristic }

public enum BackgroundMode
{
    LiveApplicationBlur,
    CustomImage,
    AnimatedBackground,
    GradientBackground,
    MusicReactive,
    Hybrid
}

public enum MediaProgressBarStyle
{
    LiquidGlass,
    MovingSnake,
    NeonArrow,
    ElectricPulse,
    Waveform,
    CometTrail,
    LiquidFill,
    SegmentedLed,
    MovingParticles,
    RailwayTrack,
    RainbowFlow,
    Heartbeat,
    GlowingOrb,
    PixelRetro,
    MinimalLine
}

public enum AnimationPreset { Minimal, Balanced, Fluid, Expressive, Cinematic, Futuristic }

public enum PerformanceMode { UltraLightweight, Balanced, HighPerformance, UltraVisual, Custom }

public enum ScrollbarVisibilityMode { Hidden, ThinFloating, AutoWhileScrolling, VisibleAccessible }

public sealed class ProgressBarSettings
{
    public MediaProgressBarStyle Style { get; set; } = MediaProgressBarStyle.LiquidGlass;
    public double TrackThickness { get; set; } = 8.0;
    public double CornerRadius { get; set; } = 6.0;
    public string PlayedColorHex { get; set; } = "#38BDF8";
    public string UnplayedColorHex { get; set; } = "#33FFFFFF";
    public string HandleColorHex { get; set; } = "#FFFFFF";
    public bool ShowHandle { get; set; } = true;
    public bool ShowTimestamps { get; set; } = true;
    public bool ShowPercentage { get; set; } = false;
    public double AnimationSpeed { get; set; } = 1.0;
    public double AnimationIntensity { get; set; } = 0.85;
    public int SegmentCount { get; set; } = 24;
    public int ParticleDensity { get; set; } = 12;
}

public sealed class AppSettingsModel
{
    // General
    public bool StartWithWindows { get; set; } = true;
    public bool StartMinimizedInTray { get; set; } = true;
    public bool OpenOnLogin { get; set; } = false;
    public bool RestoreLastWorkspace { get; set; } = true;
    public bool RestoreLastPage { get; set; } = true;
    public bool RestoreFloatingWidgets { get; set; } = false;
    public bool HideAfterAppLaunch { get; set; } = true;
    public bool HideAfterLinkOpen { get; set; } = false;
    public bool ShowLogo { get; set; } = true;
    public bool ShowGreeting { get; set; } = true;
    public string CustomGreeting { get; set; } = "";
    public bool Use24HourClock { get; set; } = true;
    public string ActiveWorkspaceId { get; set; } = "personal";
    public string ActivePageId { get; set; } = "overview";
    public SettingsComplexityMode ComplexityMode { get; set; } = SettingsComplexityMode.Basic;

    // Appearance & Theme
    public ThemeKind Theme { get; set; } = ThemeKind.LiquidGlass;
    public string PrimaryAccentHex { get; set; } = "#38BDF8";
    public string SecondaryAccentHex { get; set; } = "#A855F7";
    public double GlassOpacity { get; set; } = 0.16;
    public double BorderOpacity { get; set; } = 0.35;
    public double BorderThickness { get; set; } = 1.0;
    public double CornerRadius { get; set; } = 22.0;
    public double ShadowStrength { get; set; } = 0.32;
    public double GlobalFontScale { get; set; } = 1.0;
    public double TileSpacing { get; set; } = 14.0;
    public double OuterMargin { get; set; } = 24.0;

    // Background (6 modes)
    public BackgroundMode BackgroundMode { get; set; } = BackgroundMode.LiveApplicationBlur;
    public string? CustomImagePath { get; set; }
    public string? AnimatedBackgroundPath { get; set; }
    public string GradientStartHex { get; set; } = "#0F172A";
    public string GradientEndHex { get; set; } = "#1E3A8A";
    public double LiveBlurIntensity { get; set; } = 0.85;
    public double CustomImageBlur { get; set; } = 0.35;
    public double HybridImageOpacity { get; set; } = 0.30;
    public double BackgroundDimming { get; set; } = 0.10;
    public string TintColorHex { get; set; } = "#0F172A";
    public double TintOpacity { get; set; } = 0.12;
    public bool PauseAnimatedBgWhenHidden { get; set; } = true;

    // Animations
    public bool AnimationsEnabled { get; set; } = true;
    public AnimationPreset AnimationPreset { get; set; } = AnimationPreset.Balanced;
    public double AnimationSpeed { get; set; } = 1.0;
    public int TransitionDurationMs { get; set; } = 210;
    public bool HoverEffectsEnabled { get; set; } = true;
    public bool GlowEffectsEnabled { get; set; } = true;
    public bool ParticleEffectsEnabled { get; set; } = true;
    public bool CelebrationEffectsEnabled { get; set; } = true;
    public bool ReducedMotion { get; set; } = false;

    // Navigation & Touchpad & Scrolling
    public bool TwoFingerSwipeEnabled { get; set; } = true;
    public double SwipeSensitivity { get; set; } = 1.0;
    public bool NaturalSwipeDirection { get; set; } = true;
    public ScrollbarVisibilityMode ScrollbarMode { get; set; } = ScrollbarVisibilityMode.Hidden;
    public bool SmoothInertialScroll { get; set; } = true;
    public double ScrollSensitivity { get; set; } = 1.0;
    public bool ShowHeader { get; set; } = true;
    public bool ShowDock { get; set; } = true;

    // Media & Audio
    public ProgressBarSettings ProgressBar { get; set; } = new();
    public string VisualizerStyle { get; set; } = "SpectrumBars";
    public double VisualizerSensitivity { get; set; } = 1.0;
    public bool RotatingVinylArtwork { get; set; } = false;
    public bool DynamicArtworkColors { get; set; } = true;

    // Productivity
    public int PomodoroMinutes { get; set; } = 25;
    public int ShortBreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public int DailyWaterGoalGlasses { get; set; } = 8;
    public int WaterGlassMl { get; set; } = 250;
    public bool MoveCompletedTasksToBottom { get; set; } = true;
    public bool ShowCompletedTasks { get; set; } = true;
    public bool TaskStrikethroughAnimation { get; set; } = true;
    public bool BreakRemindersEnabled { get; set; } = false;
    public int BreakReminderIntervalMinutes { get; set; } = 45;

    // Weather & Units
    public string WeatherCity { get; set; } = "London";
    public double WeatherLat { get; set; } = 51.5074;
    public double WeatherLon { get; set; } = -0.1278;
    public bool UseFahrenheit { get; set; } = false;
    public string CurrencySymbol { get; set; } = "$";

    // Wellness & Reminders
    public HydrationSettings Hydration { get; set; } = new();
    public MedicineReminderSettings Medicine { get; set; } = new();
    public bool FloatingReminderPopupsEnabled { get; set; } = true;
    public bool ReminderFollowUpPromptEnabled { get; set; } = true;

    // Startup Branding
    public bool StartupAnimationEnabled { get; set; } = true;
    public string StartupSubtitle { get; set; } = "Your world. One gesture away.";

    // Privacy & Performance
    public bool ClipboardMonitoringEnabled { get; set; } = true;
    public bool ClipboardPersistenceEnabled { get; set; } = false;
    public int ClipboardMaxItems { get; set; } = 30;
    public bool ScreenTimeMonitoringEnabled { get; set; } = false; // Explicitly opt-in
    public PerformanceMode PerformanceMode { get; set; } = PerformanceMode.Balanced;
    public bool AdaptiveOptimizationEnabled { get; set; } = true;
    public int MonitoringIntervalMs { get; set; } = 1000;
}

public sealed class CustomThemePreset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Custom Glass";
    public ThemeKind BaseTheme { get; set; } = ThemeKind.LiquidGlass;
    public string PrimaryAccentHex { get; set; } = "#38BDF8";
    public string SecondaryAccentHex { get; set; } = "#A855F7";
    public double GlassOpacity { get; set; } = 0.16;
    public double CornerRadius { get; set; } = 22.0;
    public string TintColorHex { get; set; } = "#0F172A";
    public double TintOpacity { get; set; } = 0.12;
}
