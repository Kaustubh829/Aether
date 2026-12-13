using System.Diagnostics;
using System.Windows.Threading;
using PrismOverlay.Core.Models;
using PrismOverlay.Infrastructure.Database;
using PrismOverlay.Infrastructure.Services;
using PrismOverlay.Platform.Audio;
using PrismOverlay.Platform.Media;
using PrismOverlay.Platform.Monitoring;
using PrismOverlay.Platform.Services;

namespace PrismOverlay.App.Services;

/// <summary>
/// Shared observable state & background scheduler for all 50 features so dashboard widgets,
/// multiple pages, and floating mini-widgets stay 100% synchronized.
/// </summary>
public sealed class DashboardStateService : IDisposable
{
    private readonly DispatcherTimer _tickTimer;

    public ProductivityRepository Repo { get; }
    public ExpandedDataRepository ExpandedRepo { get; }
    public WellnessRepository WellnessRepo { get; }
    public ConfigurationService Config { get; }
    public CoreAudioService Audio { get; }
    public AudioSessionAndOutputService AudioMixer { get; }
    public WasapiLoopbackVisualizerService Visualizer { get; }
    public WindowsMediaService Media { get; }
    public SystemMonitorService SysMonitor { get; }
    public HardwareExtendedService Hardware { get; }
    public SystemUtilitiesService Utilities { get; }

    // Shared Live State
    public List<TaskItemModel> Tasks { get; private set; }
    public List<HabitItemModel> Habits { get; private set; }
    public List<NoteItemModel> Notes { get; private set; }
    public WaterDayModel Water { get; private set; }
    public List<FavouriteLinkModel> Links { get; private set; }
    public List<CountdownItemModel> Countdowns { get; private set; }
    public List<ReminderItemModel> Reminders { get; private set; }
    public List<JournalEntryModel> Journal { get; private set; }
    public List<ExpenseEntryModel> Expenses { get; private set; }
    public List<DailyGoalModel> Goals { get; private set; }
    public int TodayHydrationMl { get; set; }
    public List<MedicineItemModel> Medicines { get; private set; }
    public Dictionary<long, MedicineIntakeLog> TodayMedicineLogs { get; private set; }
    public DateTime SelectedCalendarDate { get; set; } = DateTime.Today;
    public List<string> ClipboardHistory { get; } = [];
    public List<string> FileShelf { get; } = [];
    public List<NotificationRecord> Notifications { get; } = [];
    public List<NamedTimerModel> MultiTimers { get; } =
    [
        new() { Name = "Tea / Stretch", DurationSeconds = 300, RemainingSeconds = 300 },
        new() { Name = "Deep Sprint", DurationSeconds = 900, RemainingSeconds = 900 }
    ];
    public Dictionary<string, int> ScreenTimeSeconds { get; } = new(StringComparer.OrdinalIgnoreCase);

    // Pomodoro
    public bool PomoRunning { get; set; }
    public bool PomoIsBreak { get; set; }
    public int PomoDurationSec { get; set; } = 25 * 60;
    public int PomoRemainingSec { get; set; } = 25 * 60;
    public DateTime PomoLastTickUtc { get; set; }
    public int PomoCompletedToday { get; set; }

    // Stopwatch
    public bool StopwatchRunning { get; set; }
    public TimeSpan StopwatchElapsed { get; set; }
    public DateTime StopwatchLastTickUtc { get; set; }
    public List<TimeSpan> StopwatchLaps { get; } = [];

    // Music Sleep Timer
    public bool MusicSleepActive { get; set; }
    public int MusicSleepRemainingSec { get; set; }
    public DateTime MusicSleepLastTickUtc { get; set; }

    // Latest Hardware/Media Snapshots
    public SystemMetricsSnapshot? LatestMetrics { get; private set; }
    public MediaSnapshot? LatestMedia { get; private set; }
    public WeatherSnapshot? LatestWeather { get; private set; }

    public event EventHandler? TickUpdated;
    public event EventHandler? DataChanged;
    public event EventHandler<ReminderItemModel>? ReminderDue;

    public DashboardStateService(
        ProductivityRepository repo,
        ExpandedDataRepository expandedRepo,
        WellnessRepository wellnessRepo,
        ConfigurationService config,
        CoreAudioService audio,
        AudioSessionAndOutputService audioMixer,
        WasapiLoopbackVisualizerService visualizer,
        WindowsMediaService media,
        SystemMonitorService sysMonitor,
        HardwareExtendedService hardware,
        SystemUtilitiesService utilities)
    {
        Repo = repo;
        ExpandedRepo = expandedRepo;
        WellnessRepo = wellnessRepo;
        Config = config;
        Audio = audio;
        AudioMixer = audioMixer;
        Visualizer = visualizer;
        Media = media;
        SysMonitor = sysMonitor;
        Hardware = hardware;
        Utilities = utilities;

        Tasks = Repo.GetTasks();
        Habits = ExpandedRepo.GetHabits();
        Notes = Repo.GetNotes();
        Water = Repo.GetTodayWater();
        Links = Repo.GetLinks();
        Countdowns = ExpandedRepo.GetCountdowns();
        Reminders = ExpandedRepo.GetReminders();
        Journal = ExpandedRepo.GetJournalEntries();
        Expenses = ExpandedRepo.GetExpenses();
        Goals = ExpandedRepo.GetDailyGoals();
        TodayHydrationMl = WellnessRepo.GetTodayTotalMl();
        Medicines = WellnessRepo.GetMedicines();
        TodayMedicineLogs = WellnessRepo.GetTodayMedicineLogs();

        Utilities.ClipboardTextCaptured += (_, text) =>
        {
            if (!Config.Settings.ClipboardMonitoringEnabled) return;
            ClipboardHistory.Remove(text);
            ClipboardHistory.Insert(0, text);
            while (ClipboardHistory.Count > Config.Settings.ClipboardMaxItems)
            {
                ClipboardHistory.RemoveAt(ClipboardHistory.Count - 1);
            }
            DataChanged?.Invoke(this, EventArgs.Empty);
        };

        _tickTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _tickTimer.Tick += async (_, _) => await OnSecondTickAsync();
        _tickTimer.Start();

        _ = RefreshWeatherAsync();
    }

    public bool IsOverlayVisible { get; set; }

    private async Task OnSecondTickAsync()
    {
        var nowUtc = DateTime.UtcNow;

        // 1. Pomodoro (continues when hidden)
        if (PomoRunning)
        {
            int elapsed = (int)(nowUtc - PomoLastTickUtc).TotalSeconds;
            if (elapsed >= 1)
            {
                PomoLastTickUtc = nowUtc;
                PomoRemainingSec = Math.Max(0, PomoRemainingSec - elapsed);
                if (PomoRemainingSec == 0)
                {
                    PomoRunning = false;
                    if (!PomoIsBreak) PomoCompletedToday++;
                    PushNotification("Pomodoro Complete", PomoIsBreak ? "Break finished — ready to focus." : "Focus session complete!", "Pomodoro");
                    PomoIsBreak = !PomoIsBreak;
                    PomoDurationSec = (PomoIsBreak ? Config.Settings.ShortBreakMinutes : Config.Settings.PomodoroMinutes) * 60;
                    PomoRemainingSec = PomoDurationSec;
                }
            }
        }

        // 2. Stopwatch
        if (StopwatchRunning)
        {
            StopwatchElapsed += nowUtc - StopwatchLastTickUtc;
            StopwatchLastTickUtc = nowUtc;
        }

        // 3. Multiple Timers
        foreach (var t in MultiTimers)
        {
            if (!t.IsRunning) continue;
            int elapsed = (int)(nowUtc - t.LastTickUtc).TotalSeconds;
            if (elapsed >= 1)
            {
                t.LastTickUtc = nowUtc;
                t.RemainingSeconds = Math.Max(0, t.RemainingSeconds - elapsed);
                if (t.RemainingSeconds == 0)
                {
                    t.IsRunning = false;
                    PushNotification("Timer Finished", $"{t.Name} completed.", "Timers");
                }
            }
        }

        // 4. Music Sleep Timer
        if (MusicSleepActive)
        {
            int elapsed = (int)(nowUtc - MusicSleepLastTickUtc).TotalSeconds;
            if (elapsed >= 1)
            {
                MusicSleepLastTickUtc = nowUtc;
                MusicSleepRemainingSec = Math.Max(0, MusicSleepRemainingSec - elapsed);
                if (MusicSleepRemainingSec == 0)
                {
                    MusicSleepActive = false;
                    if (LatestMedia?.IsPlaying == true)
                    {
                        await Media.TogglePlayPauseAsync();
                    }
                    PushNotification("Music Sleep Timer", "Playback paused as scheduled.", "Media");
                }
            }
        }

        // 5. Reminders check (fires floating alert even while hidden in tray)
        foreach (var r in Reminders.Where(x => !x.IsFired && !x.IsCompleted && x.TriggerAt <= DateTime.Now))
        {
            r.IsFired = true;
            ExpandedRepo.MarkReminderFired(r.Id);
            PushNotification("Reminder", r.Title, "Reminders");
            ReminderDue?.Invoke(this, r);
        }

        // 6. Opt-in Screen Time Tracking
        if (Config.Settings.ScreenTimeMonitoringEnabled)
        {
            nint fg = PrismOverlay.Platform.Interop.NativeMethods.GetForegroundWindow();
            if (fg != 0)
            {
                PrismOverlay.Platform.Interop.NativeMethods.GetWindowThreadProcessId(fg, out uint pid);
                if (pid != 0)
                {
                    try
                    {
                        using var proc = Process.GetProcessById((int)pid);
                        string name = proc.ProcessName;
                        ScreenTimeSeconds[name] = ScreenTimeSeconds.GetValueOrDefault(name) + 1;
                    }
                    catch { /* ignore */ }
                }
            }
        }

        if (IsOverlayVisible)
        {
            var metricsTask = Task.Run(() => SysMonitor.Sample());
            var mediaTask = Media.GetCurrentMediaAsync();
            await Task.WhenAll(metricsTask, mediaTask);
            LatestMetrics = metricsTask.Result;
            LatestMedia = mediaTask.Result;
        }
        else if (Visualizer.IsCapturing)
        {
            Visualizer.Stop();
        }

        TickUpdated?.Invoke(this, EventArgs.Empty);
    }

    public async Task RefreshWeatherAsync()
    {
        LatestWeather = await SystemUtilitiesService.FetchWeatherAsync(
            Config.Settings.WeatherCity,
            Config.Settings.WeatherLat,
            Config.Settings.WeatherLon);
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    public void PushNotification(string title, string message, string category)
    {
        Notifications.Insert(0, new NotificationRecord
        {
            Title = title,
            Message = message,
            Category = category,
            Timestamp = DateTime.Now
        });
        if (Notifications.Count > 100) Notifications.RemoveAt(Notifications.Count - 1);
    }

    public void NotifyDataChanged() => DataChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose() => _tickTimer.Stop();
}
