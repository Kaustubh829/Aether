using PrismOverlay.Core.Models;

namespace PrismOverlay.Core.Services;

/// <summary>
/// Central registry of all 50 functional features/widgets and builder for the
/// 6 default dashboard pages (with the 20-widget Overview page).
/// </summary>
public static class WidgetRegistry
{
    public static IReadOnlyList<WidgetDefinition> All { get; } =
    [
        // 1-20: Default Overview Widgets + Core 26
        new("tasks", 1, "Daily Task Planner", "Checklist with circular completion, streaks & priorities", WidgetCategory.Productivity, "○", WidgetSize.Large, false, "Implemented"),
        new("media_player", 9, "Now Playing Media", "Live Windows SMTC player with 15 progress bar styles", WidgetCategory.MediaAndAudio, "♫", WidgetSize.Large, false, "Implemented"),
        new("calendar", 3, "Calendar", "Monthly/weekly/daily local calendar with task sync", WidgetCategory.PersonalAndPlanning, "📅", WidgetSize.Medium, false, "Implemented"),
        new("notes", 2, "Quick Notes", "Sticky glass notes with auto-save & pinning", WidgetCategory.Productivity, "📝", WidgetSize.Medium, true, "Implemented"),
        new("water", 4, "Hydration Tracker", "Animated glass, sip/bottle/ml modes & cumulative gauge", WidgetCategory.PersonalAndPlanning, "💧", WidgetSize.Medium, false, "Implemented"),
        new("medicine", 51, "Medicine Reminder", "Local medicine schedules, 3D capsule/tablet icons & intake log", WidgetCategory.PersonalAndPlanning, "💊", WidgetSize.Medium, false, "Implemented"),
        new("pomodoro", 5, "Pomodoro Timer", "Circular focus timer accurate even when hidden", WidgetCategory.Productivity, "⏱", WidgetSize.Medium, false, "Implemented"),
        new("master_volume", 10, "Master Volume", "Real Windows system volume & mute control", WidgetCategory.MediaAndAudio, "🔊", WidgetSize.Small, false, "Implemented"),
        new("app_mixer", 11, "App Volume Mixer", "Per-application Windows audio session mixer", WidgetCategory.MediaAndAudio, "🎚", WidgetSize.Medium, false, "Implemented"),
        new("system_monitor", 13, "CPU / GPU / RAM", "Real-time hardware utilization & memory monitor", WidgetCategory.SystemAndHardware, "📊", WidgetSize.Medium, false, "Implemented"),
        new("battery", 14, "Battery Status", "Charge percentage, AC status & remaining estimate", WidgetCategory.SystemAndHardware, "🔋", WidgetSize.Small, false, "Implemented"),
        new("brightness", 15, "Brightness Slider", "Hardware display brightness via WMI / fallback info", WidgetCategory.SystemAndHardware, "☀", WidgetSize.Small, false, "Implemented"),
        new("network_speed", 16, "Network Speed", "Real-time download & upload throughput", WidgetCategory.SystemAndHardware, "🌐", WidgetSize.Small, false, "Implemented"),
        new("links", 6, "Favourite Links", "Visual website bookmarks & quick browser launch", WidgetCategory.Utilities, "🔗", WidgetSize.Medium, false, "Implemented"),
        new("habits", 27, "Habit Tracker", "Daily/weekly habits with circular check & streaks", WidgetCategory.PersonalAndPlanning, "✦", WidgetSize.Medium, false, "Implemented"),
        new("countdowns", 7, "Countdowns", "Live multi-event countdowns with target dates", WidgetCategory.PersonalAndPlanning, "⏳", WidgetSize.Medium, true, "Implemented"),
        new("weather", 28, "Weather Dashboard", "Live Open-Meteo weather, feels-like & forecast", WidgetCategory.PersonalAndPlanning, "⛅", WidgetSize.Medium, false, "Implemented"),
        new("app_launcher", 32, "App Launcher", "Pin & launch Windows apps with instant hide", WidgetCategory.Utilities, "🚀", WidgetSize.Medium, false, "Implemented"),
        new("quick_actions", 22, "Quick Actions", "Multi-step safe automation shortcut buttons", WidgetCategory.Utilities, "⚡", WidgetSize.Small, false, "Implemented"),
        new("activity_report", 26, "Daily Activity Report", "Completed tasks, focus minutes & water summary", WidgetCategory.PersonalAndPlanning, "📈", WidgetSize.Medium, false, "Implemented"),
        new("reminders", 8, "Reminders", "Scheduled local reminders with toast alerts", WidgetCategory.PersonalAndPlanning, "🔔", WidgetSize.Medium, false, "Implemented"),

        // Remaining of 26 + New 24 (27-50)
        new("audio_visualizer", 12, "Live Audio Visualizer", "Real-time WASAPI loopback + FFT spectrum", WidgetCategory.MediaAndAudio, "〰", WidgetSize.Wide, false, "Implemented"),
        new("audio_output", 25, "Audio Output Switcher", "Enumerate & switch Windows audio output devices", WidgetCategory.MediaAndAudio, "🎧", WidgetSize.Small, false, "Implemented"),
        new("clipboard", 17, "Clipboard History", "Privacy-aware local text clipboard history", WidgetCategory.Utilities, "📋", WidgetSize.Medium, false, "Implemented"),
        new("calculator", 18, "Calculator", "Safe expression calculator with history", WidgetCategory.Utilities, "🧮", WidgetSize.Small, false, "Implemented"),
        new("focus_mode", 20, "Focus Mode", "Distraction-free focus session controller", WidgetCategory.Productivity, "🎯", WidgetSize.Small, false, "Implemented"),
        new("screen_time", 29, "Screen Time Tracker", "Opt-in foreground app usage monitor", WidgetCategory.PersonalAndPlanning, "⌛", WidgetSize.Medium, false, "Implemented"),
        new("journal", 30, "Daily Journal", "Calm daily journal with mood tags & search", WidgetCategory.PersonalAndPlanning, "📓", WidgetSize.Large, false, "Implemented"),
        new("expenses", 31, "Expense Tracker", "Local income/expense tracker with CSV export", WidgetCategory.PersonalAndPlanning, "💳", WidgetSize.Medium, false, "Implemented"),
        new("folders", 33, "Favourite Folders", "Pin & open Windows folders in File Explorer", WidgetCategory.Utilities, "📁", WidgetSize.Small, false, "Implemented"),
        new("recent_files", 34, "Recent Files", "Windows recent files & quick open", WidgetCategory.Utilities, "📄", WidgetSize.Medium, false, "Implemented"),
        new("storage", 35, "Storage Monitor", "Drive capacities & circular usage gauges", WidgetCategory.SystemAndHardware, "💾", WidgetSize.Medium, false, "Implemented"),
        new("temperature", 36, "Temperature Monitor", "Hardware thermal readings where supported", WidgetCategory.SystemAndHardware, "🌡", WidgetSize.Small, false, "Implemented"),
        new("system_controls", 37, "Quick System Controls", "Wi-Fi, Bluetooth, Night Light, Sound & Settings", WidgetCategory.SystemAndHardware, "⚙", WidgetSize.Medium, false, "Implemented"),
        new("power_controls", 38, "Power Controls", "Lock, Sleep, Restart, Shutdown with confirmation", WidgetCategory.SystemAndHardware, "⏻", WidgetSize.Small, false, "Implemented"),
        new("world_clock", 39, "World Clock", "Multiple time zones with DST & day/night badge", WidgetCategory.PersonalAndPlanning, "🌍", WidgetSize.Medium, true, "Implemented"),
        new("stopwatch", 40, "Stopwatch", "High-precision stopwatch with lap recording", WidgetCategory.Utilities, "⏲", WidgetSize.Small, false, "Implemented"),
        new("multi_timers", 41, "Multiple Timers", "Independent named countdown timers", WidgetCategory.Utilities, "⏰", WidgetSize.Medium, true, "Implemented"),
        new("music_sleep", 42, "Music Sleep Timer", "Pause media after duration or track", WidgetCategory.MediaAndAudio, "🌙", WidgetSize.Small, false, "Implemented"),
        new("password_gen", 43, "Password Generator", "CSPRNG local password & passphrase generator", WidgetCategory.Utilities, "🔑", WidgetSize.Small, false, "Implemented"),
        new("unit_converter", 44, "Unit Converter", "Length, weight, temp, storage & speed converter", WidgetCategory.Utilities, "⇄", WidgetSize.Small, false, "Implemented"),
        new("color_picker", 45, "Screen Colour Picker", "Pick pixel HEX/RGB/HSL from screen", WidgetCategory.Utilities, "🎨", WidgetSize.Small, false, "Implemented"),
        new("screenshot", 46, "Screenshot Utility", "User-triggered full/region capture to clipboard/file", WidgetCategory.Utilities, "📷", WidgetSize.Small, false, "Implemented"),
        new("file_shelf", 47, "Personal File Shelf", "Temporary drag-and-drop file reference shelf", WidgetCategory.Utilities, "🗂", WidgetSize.Medium, false, "Implemented"),
        new("daily_goals", 48, "Daily Goals", "Measurable personal goals with progress bars", WidgetCategory.Productivity, "🏆", WidgetSize.Medium, false, "Implemented"),
        new("break_reminders", 49, "Break & Posture", "Configurable posture & eye-rest break intervals", WidgetCategory.PersonalAndPlanning, "🧘", WidgetSize.Small, false, "Implemented"),
        new("notifications", 50, "Notification Center", "Unified local alert & reminder history", WidgetCategory.PersonalAndPlanning, "📬", WidgetSize.Medium, false, "Implemented"),
        new("custom_widget", 24, "Custom Glass Tile", "Custom quote, digital/analog clock or photo tile", WidgetCategory.PersonalAndPlanning, "✨", WidgetSize.Small, true, "Implemented")
    ];

    public static WidgetDefinition? Find(string widgetId) =>
        All.FirstOrDefault(w => string.Equals(w.Id, widgetId, StringComparison.OrdinalIgnoreCase));

    public static List<DashboardPageConfig> CreateDefaultPages()
    {
        return
        [
            new DashboardPageConfig
            {
                Id = "overview",
                Name = "Overview",
                Icon = "◈",
                Order = 0,
                Widgets = CreateInstances(
                    ("water", WidgetSize.Medium),
                    ("medicine", WidgetSize.Medium),
                    ("tasks", WidgetSize.Large),
                    ("media_player", WidgetSize.Large),
                    ("calendar", WidgetSize.Medium),
                    ("notes", WidgetSize.Medium),
                    ("pomodoro", WidgetSize.Medium),
                    ("master_volume", WidgetSize.Small),
                    ("app_mixer", WidgetSize.Medium),
                    ("system_monitor", WidgetSize.Medium),
                    ("battery", WidgetSize.Small),
                    ("brightness", WidgetSize.Small),
                    ("network_speed", WidgetSize.Small),
                    ("links", WidgetSize.Medium),
                    ("habits", WidgetSize.Medium),
                    ("countdowns", WidgetSize.Medium),
                    ("weather", WidgetSize.Medium),
                    ("app_launcher", WidgetSize.Medium),
                    ("quick_actions", WidgetSize.Small),
                    ("activity_report", WidgetSize.Medium))
            },
            new DashboardPageConfig
            {
                Id = "productivity",
                Name = "Productivity",
                Icon = "✓",
                Order = 1,
                Widgets = CreateInstances(
                    ("tasks", WidgetSize.Large),
                    ("pomodoro", WidgetSize.Medium),
                    ("notes", WidgetSize.Medium),
                    ("habits", WidgetSize.Medium),
                    ("daily_goals", WidgetSize.Medium),
                    ("journal", WidgetSize.Large),
                    ("reminders", WidgetSize.Medium),
                    ("focus_mode", WidgetSize.Small))
            },
            new DashboardPageConfig
            {
                Id = "media",
                Name = "Media & Audio",
                Icon = "♫",
                Order = 2,
                Widgets = CreateInstances(
                    ("media_player", WidgetSize.ExtraLarge),
                    ("audio_visualizer", WidgetSize.Wide),
                    ("master_volume", WidgetSize.Small),
                    ("app_mixer", WidgetSize.Large),
                    ("audio_output", WidgetSize.Medium),
                    ("music_sleep", WidgetSize.Small))
            },
            new DashboardPageConfig
            {
                Id = "system",
                Name = "System Controls",
                Icon = "⚙",
                Order = 3,
                Widgets = CreateInstances(
                    ("system_monitor", WidgetSize.Large),
                    ("storage", WidgetSize.Medium),
                    ("temperature", WidgetSize.Small),
                    ("network_speed", WidgetSize.Medium),
                    ("battery", WidgetSize.Small),
                    ("brightness", WidgetSize.Small),
                    ("system_controls", WidgetSize.Medium),
                    ("power_controls", WidgetSize.Small))
            },
            new DashboardPageConfig
            {
                Id = "personal",
                Name = "Personal Space",
                Icon = "✦",
                Order = 4,
                Widgets = CreateInstances(
                    ("weather", WidgetSize.Medium),
                    ("world_clock", WidgetSize.Medium),
                    ("expenses", WidgetSize.Medium),
                    ("water", WidgetSize.Small),
                    ("countdowns", WidgetSize.Medium),
                    ("break_reminders", WidgetSize.Small),
                    ("notifications", WidgetSize.Medium),
                    ("custom_widget", WidgetSize.Small))
            },
            new DashboardPageConfig
            {
                Id = "utilities",
                Name = "Utilities",
                Icon = "⌘",
                Order = 5,
                Widgets = CreateInstances(
                    ("calculator", WidgetSize.Small),
                    ("clipboard", WidgetSize.Medium),
                    ("password_gen", WidgetSize.Small),
                    ("unit_converter", WidgetSize.Small),
                    ("stopwatch", WidgetSize.Small),
                    ("multi_timers", WidgetSize.Medium),
                    ("color_picker", WidgetSize.Small),
                    ("screenshot", WidgetSize.Small),
                    ("folders", WidgetSize.Small),
                    ("recent_files", WidgetSize.Medium),
                    ("file_shelf", WidgetSize.Medium),
                    ("screen_time", WidgetSize.Medium))
            }
        ];
    }

    private static List<WidgetInstanceConfig> CreateInstances(params (string Id, WidgetSize Size)[] items)
    {
        var list = new List<WidgetInstanceConfig>(items.Length);
        for (int i = 0; i < items.Length; i++)
        {
            list.Add(new WidgetInstanceConfig
            {
                WidgetId = items[i].Id,
                Size = items[i].Size,
                Order = i
            });
        }
        return list;
    }
}
