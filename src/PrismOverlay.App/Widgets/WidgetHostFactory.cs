using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using PrismOverlay.App.Controls;
using PrismOverlay.App.Services;
using PrismOverlay.Core.Models;
using PrismOverlay.Core.Services;
using PrismOverlay.Platform.Services;

namespace PrismOverlay.App.Widgets;

/// <summary>
/// Builds reusable glass widget cards and interactive UI for all 50 registered features.
/// </summary>
public sealed partial class WidgetHostFactory
{
    private readonly DashboardStateService _state;
    private readonly Action _requestLayoutRebuild;
    private readonly Action _hideOverlay;
    private readonly Action<string> _switchPage;
    private readonly List<Action> _activeUnsubscribers = [];

    public void DisposeActivePageSubscriptions()
    {
        foreach (var unsub in _activeUnsubscribers)
        {
            unsub();
        }
        _activeUnsubscribers.Clear();
    }

    private void SubscribeTick(FrameworkElement owner, Action handler)
    {
        void OnTick(object? s, EventArgs e)
        {
            if (owner.IsLoaded) owner.Dispatcher.BeginInvoke(handler);
        }
        _state.TickUpdated += OnTick;
        _activeUnsubscribers.Add(() => _state.TickUpdated -= OnTick);
    }

    private void SubscribeData(FrameworkElement owner, Action handler)
    {
        void OnData(object? s, EventArgs e)
        {
            if (owner.IsLoaded) owner.Dispatcher.BeginInvoke(handler);
        }
        _state.DataChanged += OnData;
        _activeUnsubscribers.Add(() => _state.DataChanged -= OnData);
    }

    public WidgetHostFactory(
        DashboardStateService state,
        Action requestLayoutRebuild,
        Action hideOverlay,
        Action<string> switchPage)
    {
        _state = state;
        _requestLayoutRebuild = requestLayoutRebuild;
        _hideOverlay = hideOverlay;
        _switchPage = switchPage;
    }

    public Border BuildWidgetCard(
        WidgetInstanceConfig instance,
        DashboardPageConfig page,
        bool isEditMode)
    {
        var def = WidgetRegistry.Find(instance.WidgetId);
        string title = instance.CustomTitle ?? def?.Name ?? instance.WidgetId;
        string icon = def?.Icon ?? "◈";

        double width = instance.Size switch
        {
            WidgetSize.ExtraSmall => 225,
            WidgetSize.Small => 260,
            WidgetSize.Medium => 365,
            WidgetSize.Large => 465,
            WidgetSize.Wide or WidgetSize.ExtraLarge => 610,
            _ => 365
        };

        var card = new Border
        {
            Style = (Style)Application.Current.FindResource("GlassTileStyle"),
            Width = width,
            MinHeight = instance.Size <= WidgetSize.Small ? 128 : 160,
            Padding = instance.Size <= WidgetSize.Small ? new Thickness(14) : new Thickness(18),
            Margin = new Thickness(0, 0, _state.Config.Settings.TileSpacing, _state.Config.Settings.TileSpacing),
            Tag = instance
        };

        if (instance.OpacityOverride.HasValue)
        {
            card.Opacity = Math.Clamp(instance.OpacityOverride.Value, 0.25, 1.0);
        }

        // Right-click Context Menu
        var menu = new ContextMenu();
        AddSizeMenuItem(menu, "Resize: Small", instance, WidgetSize.Small);
        AddSizeMenuItem(menu, "Resize: Medium", instance, WidgetSize.Medium);
        AddSizeMenuItem(menu, "Resize: Large", instance, WidgetSize.Large);
        AddSizeMenuItem(menu, "Resize: Wide", instance, WidgetSize.Wide);
        menu.Items.Add(new Separator());
        var detachItem = new MenuItem { Header = "Detach to Floating Window" };
        detachItem.Click += (_, _) =>
        {
            var body = CreateWidgetBody(instance);
            new FloatingWidgetWindow(title, body).Show();
        };
        menu.Items.Add(detachItem);

        var moveMenu = new MenuItem { Header = "Move to Page" };
        foreach (var targetPage in _state.Config.Pages)
        {
            if (targetPage.Id == page.Id) continue;
            var pItem = new MenuItem { Header = targetPage.Name };
            pItem.Click += (_, _) =>
            {
                page.Widgets.Remove(instance);
                targetPage.Widgets.Add(instance);
                _state.Config.SavePages();
                _requestLayoutRebuild();
            };
            moveMenu.Items.Add(pItem);
        }
        menu.Items.Add(moveMenu);

        var removeItem = new MenuItem { Header = "Remove from Page (keeps data)" };
        removeItem.Click += (_, _) =>
        {
            page.Widgets.Remove(instance);
            _state.Config.SavePages();
            _requestLayoutRebuild();
        };
        menu.Items.Add(removeItem);
        card.ContextMenu = menu;

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // Header bar
        var header = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        var titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleStack.Children.Add(new TextBlock { Text = icon, FontSize = 13, Margin = new Thickness(0, 0, 7, 0), Foreground = (Brush)Application.Current.FindResource("AccentBrush") });
        titleStack.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White });
        header.Children.Add(titleStack);

        if (isEditMode)
        {
            var editBar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var leftBtn = SmallGlassBtn("◀", () => MoveWidget(page, instance, -1));
            var rightBtn = SmallGlassBtn("▶", () => MoveWidget(page, instance, 1));
            var sizeBtn = SmallGlassBtn("⤢", () => CycleSize(instance));
            var delBtn = SmallGlassBtn("✕", () =>
            {
                page.Widgets.Remove(instance);
                _state.Config.SavePages();
                _requestLayoutRebuild();
            });
            editBar.Children.Add(leftBtn);
            editBar.Children.Add(rightBtn);
            editBar.Children.Add(sizeBtn);
            editBar.Children.Add(delBtn);
            header.Children.Add(editBar);
        }

        Grid.SetRow(header, 0);
        root.Children.Add(header);

        var bodyContent = CreateWidgetBody(instance);
        Grid.SetRow(bodyContent, 1);
        root.Children.Add(bodyContent);

        card.Child = root;
        return card;
    }

    private void AddSizeMenuItem(ContextMenu menu, string label, WidgetInstanceConfig inst, WidgetSize size)
    {
        var item = new MenuItem { Header = label };
        item.Click += (_, _) =>
        {
            inst.Size = size;
            _state.Config.SavePages();
            _requestLayoutRebuild();
        };
        menu.Items.Add(item);
    }

    private void MoveWidget(DashboardPageConfig page, WidgetInstanceConfig inst, int delta)
    {
        int idx = page.Widgets.IndexOf(inst);
        int target = Math.Clamp(idx + delta, 0, page.Widgets.Count - 1);
        if (idx == target || idx < 0) return;
        page.Widgets.RemoveAt(idx);
        page.Widgets.Insert(target, inst);
        _state.Config.SavePages();
        _requestLayoutRebuild();
    }

    private void CycleSize(WidgetInstanceConfig inst)
    {
        inst.Size = inst.Size switch
        {
            WidgetSize.Small => WidgetSize.Medium,
            WidgetSize.Medium => WidgetSize.Large,
            WidgetSize.Large => WidgetSize.Wide,
            _ => WidgetSize.Small
        };
        _state.Config.SavePages();
        _requestLayoutRebuild();
    }

    private UIElement CreateWidgetBody(WidgetInstanceConfig instance) => instance.WidgetId switch
    {
        "tasks" => BuildTasksWidget(),
        "notes" => BuildNotesWidget(),
        "water" => new HydrationTrackerControl(_state),
        "medicine" => new MedicineReminderControl(_state),
        "pomodoro" => BuildPomodoroWidget(),
        "media_player" => BuildMediaPlayerWidget(),
        "audio_visualizer" => BuildVisualizerWidget(),
        "master_volume" => BuildMasterVolumeWidget(),
        "app_mixer" => BuildAppMixerWidget(),
        "audio_output" => BuildAudioOutputWidget(),
        "music_sleep" => BuildMusicSleepWidget(),
        "calendar" => BuildCalendarWidget(),
        "links" => BuildLinksWidget(),
        "habits" => BuildHabitsWidget(),
        "countdowns" => BuildCountdownsWidget(),
        "reminders" => BuildRemindersWidget(),
        "weather" => BuildWeatherWidget(),
        "activity_report" => BuildActivityReportWidget(),
        "journal" => BuildJournalWidget(),
        "expenses" => BuildExpensesWidget(),
        "daily_goals" => BuildDailyGoalsWidget(),
        "focus_mode" => BuildFocusModeWidget(),
        _ => BuildSystemOrUtilityWidget(instance.WidgetId)
    };

    private UIElement BuildTasksWidget()
    {
        var sp = new StackPanel();
        string activeView = "Today";
        DateTime scheduleDate = DateTime.Today;

        var viewRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        var input = new TextBox { Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"), Margin = new Thickness(0, 0, 0, 6), ToolTip = "Type a task and press Enter" };
        var schedRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        var listPanel = new StackPanel();
        var progText = new TextBlock { FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)), Margin = new Thickness(0, 0, 0, 4) };

        void Refresh()
        {
            listPanel.Children.Clear();
            var today = DateTime.Today;
            IEnumerable<TaskItemModel> query = _state.Tasks;
            query = activeView switch
            {
                "Today" => query.Where(t => !t.DueDate.HasValue || t.DueDate.Value.Date == today),
                "Upcoming" => query.Where(t => t.DueDate.HasValue && t.DueDate.Value.Date > today),
                "Overdue" => query.Where(t => !t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value.Date < today),
                _ => query
            };
            if (!_state.Config.Settings.ShowCompletedTasks) query = query.Where(t => !t.IsCompleted);

            foreach (var t in query.Take(7))
            {
                listPanel.Children.Add(new TaskItemRow(t,
                    (task, done) =>
                    {
                        _state.Repo.SetTaskCompleted(task.Id, done);
                        _state.NotifyDataChanged();
                    },
                    task =>
                    {
                        _state.Repo.DeleteTask(task.Id);
                        _state.Tasks.Remove(task);
                        _state.NotifyDataChanged();
                    }));
            }
            progText.Text = $"{_state.Tasks.Count(x => x.IsCompleted)}/{_state.Tasks.Count} completed ({activeView})";
        }

        foreach (string v in new[] { "Today", "Upcoming", "Overdue", "All" })
        {
            var vBtn = SmallGlassBtn(v, () => { activeView = v; Refresh(); });
            viewRow.Children.Add(vBtn);
        }

        var schedLabel = new TextBlock { Text = "Due: Today", FontSize = 10.5, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        schedRow.Children.Add(schedLabel);
        schedRow.Children.Add(SmallGlassBtn("Today", () => { scheduleDate = DateTime.Today; schedLabel.Text = "Due: Today"; }));
        schedRow.Children.Add(SmallGlassBtn("Tomorrow", () => { scheduleDate = DateTime.Today.AddDays(1); schedLabel.Text = "Due: Tomorrow"; }));
        schedRow.Children.Add(SmallGlassBtn("Cal Date", () => { scheduleDate = _state.SelectedCalendarDate; schedLabel.Text = $"Due: {scheduleDate:MMM d}"; }));

        input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(input.Text))
            {
                _state.Tasks.Insert(0, _state.Repo.AddTask(input.Text, TaskPriority.Medium, scheduleDate));
                input.Text = string.Empty;
                _state.NotifyDataChanged();
            }
        };

        Refresh();
        SubscribeData(sp, Refresh);
        sp.Children.Add(progText);
        sp.Children.Add(viewRow);
        sp.Children.Add(input);
        sp.Children.Add(schedRow);
        sp.Children.Add(listPanel);
        return sp;
    }

    private UIElement BuildNotesWidget()
    {
        var note = _state.Notes.FirstOrDefault() ?? _state.Repo.SaveNote(new NoteItemModel { Title = "Quick Note", Content = "" });
        if (!_state.Notes.Contains(note)) _state.Notes.Insert(0, note);

        var box = new TextBox
        {
            Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 115,
            VerticalContentAlignment = VerticalAlignment.Top,
            Text = note.Content
        };
        box.TextChanged += (_, _) =>
        {
            note.Content = box.Text;
            _state.Repo.SaveNote(note);
        };
        return box;
    }

    private UIElement BuildWaterWidget()
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var label = new TextBlock { FontSize = 13, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 8) };
        var bar = new ProgressBar { Height = 8, Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248)), BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 0, 10) };

        void Update()
        {
            label.Text = $"{_state.Water.Glasses} / {_state.Water.GoalGlasses} glasses ({_state.Water.TotalMl} ml)";
            bar.Maximum = Math.Max(1, _state.Water.GoalGlasses);
            bar.Value = _state.Water.Glasses;
        }
        Update();

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(GlassBtn("-1", () => { if (_state.Water.Glasses > 0) { _state.Water.Glasses--; _state.Repo.SaveWater(_state.Water); Update(); } }));
        row.Children.Add(AccentBtn("+1 Glass", () => { _state.Water.Glasses++; _state.Repo.SaveWater(_state.Water); Update(); }));

        sp.Children.Add(label);
        sp.Children.Add(bar);
        sp.Children.Add(row);
        return sp;
    }

    private UIElement BuildPomodoroWidget()
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var timeTxt = new TextBlock { FontSize = 28, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
        var subTxt = new TextBlock { FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), Margin = new Thickness(0, 0, 0, 10) };
        var startBtn = AccentBtn(_state.PomoRunning ? "Pause" : "Start", () =>
        {
            _state.PomoRunning = !_state.PomoRunning;
            _state.PomoLastTickUtc = DateTime.UtcNow;
        });

        void Refresh()
        {
            timeTxt.Text = $"{_state.PomoRemainingSec / 60:D2}:{_state.PomoRemainingSec % 60:D2}";
            subTxt.Text = $"{(_state.PomoIsBreak ? "BREAK" : "FOCUS")} • {_state.PomoCompletedToday} sessions today";
            startBtn.Content = _state.PomoRunning ? "Pause" : "Start";
        }
        Refresh();
        SubscribeTick(sp, Refresh);

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(startBtn);
        row.Children.Add(GlassBtn("Reset", () => { _state.PomoRunning = false; _state.PomoRemainingSec = _state.PomoDurationSec; Refresh(); }));
        row.Children.Add(GlassBtn("Skip", () =>
        {
            _state.PomoRunning = false;
            _state.PomoIsBreak = !_state.PomoIsBreak;
            _state.PomoDurationSec = (_state.PomoIsBreak ? _state.Config.Settings.ShortBreakMinutes : _state.Config.Settings.PomodoroMinutes) * 60;
            _state.PomoRemainingSec = _state.PomoDurationSec;
            Refresh();
        }));

        sp.Children.Add(timeTxt);
        sp.Children.Add(subTxt);
        sp.Children.Add(row);
        return sp;
    }

    private UIElement BuildMediaPlayerWidget()
    {
        var root = new StackPanel();
        var top = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var artBorder = new Border { Width = 72, Height = 72, CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)) };
        var artImg = new Image { Stretch = Stretch.UniformToFill };
        artBorder.Child = artImg;
        Grid.SetColumn(artBorder, 0);
        top.Children.Add(artBorder);

        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var titleTxt = new TextBlock { Text = "Nothing Playing", FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis };
        var artistTxt = new TextBlock { Text = "Play media in Brave, Spotify, or Windows", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 8) };
        var controls = new StackPanel { Orientation = Orientation.Horizontal };
        var playBtn = AccentBtn("▶", async () => await _state.Media.TogglePlayPauseAsync());
        controls.Children.Add(GlassBtn("⏮", async () => await _state.Media.PreviousAsync()));
        controls.Children.Add(playBtn);
        controls.Children.Add(GlassBtn("⏭", async () => await _state.Media.NextAsync()));

        // Quick Progress Bar style cycler right on the media tile
        controls.Children.Add(GlassBtn("✨ Style", () =>
        {
            var values = Enum.GetValues<MediaProgressBarStyle>();
            int next = ((int)_state.Config.Settings.ProgressBar.Style + 1) % values.Length;
            _state.Config.Settings.ProgressBar.Style = values[next];
            _state.Config.SaveSettings();
        }));

        info.Children.Add(titleTxt);
        info.Children.Add(artistTxt);
        info.Children.Add(controls);
        Grid.SetColumn(info, 2);
        top.Children.Add(info);

        var progressBar = new CreativeMediaProgressBar();
        progressBar.SeekRequested += async (_, frac) =>
        {
            if (_state.LatestMedia is { Duration.TotalSeconds: > 0 } m)
            {
                await _state.Media.SeekAsync(TimeSpan.FromSeconds(m.Duration.TotalSeconds * frac));
            }
        };

        SubscribeTick(root, () =>
        {
            var m = _state.LatestMedia;
            if (m is null) return;
            titleTxt.Text = m.Title;
            artistTxt.Text = m.Artist;
            playBtn.Content = m.IsPlaying ? "⏸" : "▶";
            artImg.Source = m.Thumbnail;
            double frac = m.Duration.TotalSeconds > 0 ? m.Position.TotalSeconds / m.Duration.TotalSeconds : 0;
            progressBar.UpdateState(frac, m.Position, m.Duration, m.IsPlaying, m.CanSeek, _state.Config.Settings.ProgressBar);
        });

        root.Children.Add(top);
        root.Children.Add(progressBar);
        return root;
    }

    private UIElement BuildVisualizerWidget()
    {
        var sp = new StackPanel();
        var statusTxt = new TextBlock { Text = "WASAPI Loopback FFT", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), Margin = new Thickness(0, 0, 0, 6) };
        var barsPanel = new UniformGrid { Columns = 24, Height = 72, VerticalAlignment = VerticalAlignment.Bottom };
        var bars = new Border[24];
        for (int i = 0; i < 24; i++)
        {
            var b = new Border
            {
                Width = 6,
                Height = 4,
                CornerRadius = new CornerRadius(3),
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = (Brush)Application.Current.FindResource("AccentBrush"),
                Margin = new Thickness(1, 0, 1, 0)
            };
            bars[i] = b;
            barsPanel.Children.Add(b);
        }

        _state.Visualizer.Start();
        SubscribeTick(sp, () =>
        {
            statusTxt.Text = _state.Visualizer.Status;
            var spec = _state.Visualizer.GetSpectrumSnapshot(_state.Config.Settings.VisualizerSensitivity);
            for (int i = 0; i < 24; i++)
            {
                bars[i].Height = Math.Max(4, spec[i] * 68);
            }
        });

        sp.Children.Add(statusTxt);
        sp.Children.Add(barsPanel);
        return sp;
    }

    private UIElement BuildMasterVolumeWidget()
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var top = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        var pctTxt = new TextBlock { FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)), HorizontalAlignment = HorizontalAlignment.Left };
        bool suppress = false;
        var muteBtn = GlassBtn("Mute", () =>
        {
            var (_, muted, avail) = _state.Audio.GetMasterVolume();
            if (avail) _state.Audio.SetMuted(!muted);
        });
        muteBtn.HorizontalAlignment = HorizontalAlignment.Right;
        top.Children.Add(pctTxt);
        top.Children.Add(muteBtn);

        var slider = new Slider { Minimum = 0, Maximum = 100, Style = (Style)Application.Current.FindResource("SpatialSliderStyle") };
        slider.ValueChanged += (_, _) =>
        {
            if (suppress) return;
            int v = (int)Math.Round(slider.Value);
            _state.Audio.SetMasterVolume(v);
            pctTxt.Text = $"{v}%";
        };

        void Sync()
        {
            var (vol, muted, avail) = _state.Audio.GetMasterVolume();
            if (!avail) { pctTxt.Text = "Unavailable"; return; }
            suppress = true;
            slider.Value = vol;
            pctTxt.Text = muted ? "Muted" : $"{vol}%";
            muteBtn.Content = muted ? "Unmute" : "Mute";
            suppress = false;
        }
        Sync();
        SubscribeTick(sp, Sync);

        sp.Children.Add(top);
        sp.Children.Add(slider);
        return sp;
    }

    private UIElement BuildAppMixerWidget()
    {
        var panel = new StackPanel();
        void Refresh()
        {
            panel.Children.Clear();
            var sessions = _state.AudioMixer.GetActiveSessions();
            if (sessions.Count == 0)
            {
                panel.Children.Add(new TextBlock { Text = "No active audio sessions.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
                return;
            }
            foreach (var s in sessions.Take(4))
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.Children.Add(new TextBlock { Text = s.AppName, FontSize = 11.5, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
                var sl = new Slider { Minimum = 0, Maximum = 100, Value = s.VolumePercent, Style = (Style)Application.Current.FindResource("SpatialSliderStyle") };
                sl.ValueChanged += (_, _) => _state.AudioMixer.SetSessionVolume(s.ProcessId, (int)sl.Value);
                Grid.SetColumn(sl, 1);
                row.Children.Add(sl);
                panel.Children.Add(row);
            }
        }
        Refresh();
        var wrap = new StackPanel();
        wrap.Children.Add(panel);
        wrap.Children.Add(GlassBtn("↻ Refresh Sessions", Refresh));
        return wrap;
    }

    private UIElement BuildAudioOutputWidget()
    {
        var sp = new StackPanel();
        void Refresh()
        {
            sp.Children.Clear();
            foreach (var dev in _state.AudioMixer.GetOutputDevices().Take(4))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = (dev.IsDefault ? "● " : "○ ") + dev.FriendlyName,
                    FontSize = 12,
                    Foreground = dev.IsDefault ? new SolidColorBrush(Color.FromRgb(125, 211, 252)) : Brushes.White,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 4)
                });
            }
            sp.Children.Add(GlassBtn("Open Sound Settings", () => SystemUtilitiesService.OpenWindowsSettings("ms-settings:sound")));
        }
        Refresh();
        return sp;
    }

    private UIElement BuildMusicSleepWidget()
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var txt = new TextBlock { FontSize = 13, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 8) };
        void Refresh() => txt.Text = _state.MusicSleepActive ? $"Pausing media in {_state.MusicSleepRemainingSec / 60:D2}:{_state.MusicSleepRemainingSec % 60:D2}" : "Sleep timer off";
        Refresh();
        SubscribeTick(sp, Refresh);

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(AccentBtn("15m", () => { _state.MusicSleepRemainingSec = 900; _state.MusicSleepActive = true; _state.MusicSleepLastTickUtc = DateTime.UtcNow; Refresh(); }));
        row.Children.Add(AccentBtn("30m", () => { _state.MusicSleepRemainingSec = 1800; _state.MusicSleepActive = true; _state.MusicSleepLastTickUtc = DateTime.UtcNow; Refresh(); }));
        row.Children.Add(GlassBtn("Cancel", () => { _state.MusicSleepActive = false; Refresh(); }));
        sp.Children.Add(txt);
        sp.Children.Add(row);
        return sp;
    }

    private static Button GlassBtn(string text, Action onClick)
    {
        var btn = new Button { Content = text, Style = (Style)Application.Current.FindResource("GlassButtonStyle"), Margin = new Thickness(0, 0, 6, 0) };
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static Button AccentBtn(string text, Action onClick)
    {
        var btn = new Button { Content = text, Style = (Style)Application.Current.FindResource("AccentPillButtonStyle"), Margin = new Thickness(0, 0, 6, 0) };
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static Button SmallGlassBtn(string text, Action onClick)
    {
        var btn = new Button { Content = text, Style = (Style)Application.Current.FindResource("GlassButtonStyle"), Padding = new Thickness(6, 2, 6, 2), FontSize = 11, Margin = new Thickness(3, 0, 0, 0) };
        btn.Click += (_, _) => onClick();
        return btn;
    }
}
