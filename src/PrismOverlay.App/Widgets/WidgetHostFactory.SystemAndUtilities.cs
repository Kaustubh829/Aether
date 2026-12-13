using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using PrismOverlay.Core.Models;
using PrismOverlay.Core.Services;
using PrismOverlay.Platform.Services;

namespace PrismOverlay.App.Widgets;

public sealed partial class WidgetHostFactory
{
    private UIElement BuildCalendarWidget()
    {
        var sp = new StackPanel();
        DateTime displayMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

        var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        var monthTitle = new TextBlock { FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)), VerticalAlignment = VerticalAlignment.Center };
        var navStack = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var grid = new UniformGrid { Columns = 7, Margin = new Thickness(0, 0, 0, 6) };
        var dayTasksPanel = new StackPanel();
        var quickTaskBox = new TextBox { Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"), ToolTip = "Add task on selected date + Enter", Margin = new Thickness(0, 4, 0, 0) };

        void Render()
        {
            monthTitle.Text = displayMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            grid.Children.Clear();
            string[] days = ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"];
            foreach (var d in days)
            {
                grid.Children.Add(new TextBlock { Text = d, FontSize = 10, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), HorizontalAlignment = HorizontalAlignment.Center });
            }

            for (int i = 0; i < (int)displayMonth.DayOfWeek; i++) grid.Children.Add(new Border());

            int total = DateTime.DaysInMonth(displayMonth.Year, displayMonth.Month);
            for (int day = 1; day <= total; day++)
            {
                var date = new DateTime(displayMonth.Year, displayMonth.Month, day);
                bool isToday = date == DateTime.Today;
                bool isSelected = date == _state.SelectedCalendarDate.Date;

                var dayTasks = _state.Tasks.Where(t => t.DueDate?.Date == date).ToList();
                bool hasPending = dayTasks.Any(t => !t.IsCompleted);
                bool hasDone = dayTasks.Any(t => t.IsCompleted);

                var cell = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Background = isSelected ? (Brush)Application.Current.FindResource("AccentBrush")
                        : isToday ? new SolidColorBrush(Color.FromArgb(60, 56, 189, 248))
                        : Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    Margin = new Thickness(1),
                    Padding = new Thickness(1)
                };
                var cellStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                cellStack.Children.Add(new TextBlock { Text = day.ToString(), FontSize = 10.5, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center });
                if (hasPending || hasDone)
                {
                    cellStack.Children.Add(new Border
                    {
                        Width = 4, Height = 4, CornerRadius = new CornerRadius(2),
                        Background = hasPending ? (date < DateTime.Today ? Brushes.OrangeRed : Brushes.SkyBlue) : Brushes.LightGreen,
                        HorizontalAlignment = HorizontalAlignment.Center
                    });
                }
                cell.Child = cellStack;
                cell.MouseLeftButtonUp += (_, _) => { _state.SelectedCalendarDate = date; Render(); };
                grid.Children.Add(cell);
            }

            dayTasksPanel.Children.Clear();
            var selected = _state.SelectedCalendarDate.Date;
            dayTasksPanel.Children.Add(new TextBlock { Text = $"Tasks for {selected:MMM d}:", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), Margin = new Thickness(0, 0, 0, 3) });
            var matching = _state.Tasks.Where(t => t.DueDate?.Date == selected).Take(3).ToList();
            if (matching.Count == 0)
            {
                dayTasksPanel.Children.Add(new TextBlock { Text = "No tasks scheduled.", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)) });
            }
            else
            {
                foreach (var t in matching)
                {
                    dayTasksPanel.Children.Add(new TextBlock { Text = $"{(t.IsCompleted ? "●" : "○")} {t.Title}", FontSize = 11.5, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis });
                }
            }
        }

        navStack.Children.Add(SmallGlassBtn("◀", () => { displayMonth = displayMonth.AddMonths(-1); Render(); }));
        navStack.Children.Add(SmallGlassBtn("▶", () => { displayMonth = displayMonth.AddMonths(1); Render(); }));
        header.Children.Add(monthTitle);
        header.Children.Add(navStack);

        quickTaskBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(quickTaskBox.Text))
            {
                _state.Tasks.Insert(0, _state.Repo.AddTask(quickTaskBox.Text, TaskPriority.Medium, _state.SelectedCalendarDate));
                quickTaskBox.Text = string.Empty;
                _state.NotifyDataChanged();
            }
        };

        Render();
        SubscribeData(sp, Render);
        sp.Children.Add(header);
        sp.Children.Add(grid);
        sp.Children.Add(dayTasksPanel);
        sp.Children.Add(quickTaskBox);
        return sp;
    }

    private UIElement BuildLinksWidget()
    {
        var wrap = new WrapPanel();
        foreach (var link in _state.Links)
        {
            wrap.Children.Add(GlassBtn($"{link.IconGlyph} {link.Name}", () =>
            {
                if (Uri.TryCreate(link.Url, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
                    if (_state.Config.Settings.HideAfterLinkOpen) _hideOverlay();
                }
            }));
        }
        return wrap;
    }

    private UIElement BuildHabitsWidget()
    {
        var sp = new StackPanel();
        var input = new TextBox { Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"), Margin = new Thickness(0, 0, 0, 6), ToolTip = "New habit + Enter" };
        var list = new StackPanel();

        void Refresh()
        {
            list.Children.Clear();
            foreach (var h in _state.Habits.Take(5))
            {
                var btn = new Button
                {
                    Content = $"{(h.CompletedToday ? "●" : "○")} {h.Name}  ({h.Streak}d streak)",
                    Style = h.CompletedToday ? (Style)Application.Current.FindResource("AccentPillButtonStyle") : (Style)Application.Current.FindResource("GlassButtonStyle"),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 0, 0, 5)
                };
                btn.Click += (_, _) => { _state.ExpandedRepo.ToggleHabitToday(h); Refresh(); };
                list.Children.Add(btn);
            }
        }
        input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(input.Text))
            {
                _state.Habits.Add(_state.ExpandedRepo.AddHabit(input.Text));
                input.Text = string.Empty;
                Refresh();
            }
        };
        Refresh();
        sp.Children.Add(input);
        sp.Children.Add(list);
        return sp;
    }

    private UIElement BuildCountdownsWidget()
    {
        var sp = new StackPanel();
        var list = new StackPanel();
        void Refresh()
        {
            list.Children.Clear();
            if (_state.Countdowns.Count == 0)
            {
                list.Children.Add(new TextBlock { Text = "No countdowns yet.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
                return;
            }
            foreach (var c in _state.Countdowns.Take(4))
            {
                var rem = c.TargetDate - DateTime.Now;
                string label = rem.TotalSeconds > 0 ? $"{(int)rem.TotalDays}d {rem.Hours}h {rem.Minutes}m" : "Reached!";
                list.Children.Add(new TextBlock { Text = $"⏳ {c.Title} — {label}", FontSize = 12.5, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
            }
        }
        Refresh();
        SubscribeTick(sp, Refresh);
        sp.Children.Add(list);
        sp.Children.Add(GlassBtn("+ 7-Day Target", () =>
        {
            _state.Countdowns.Add(_state.ExpandedRepo.AddCountdown("Weekly Milestone", DateTime.Now.AddDays(7)));
            Refresh();
        }));
        return sp;
    }

    private UIElement BuildRemindersWidget()
    {
        var sp = new StackPanel();
        var input = new TextBox { Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"), Margin = new Thickness(0, 0, 0, 6), ToolTip = "Reminder (+10m) & press Enter" };
        var list = new StackPanel();
        void Refresh()
        {
            list.Children.Clear();
            foreach (var r in _state.Reminders.Where(x => !x.IsCompleted).Take(4))
            {
                list.Children.Add(new TextBlock { Text = $"🔔 {r.Title} ({r.TriggerAt:HH:mm})", FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
            }
            if (list.Children.Count == 0)
            {
                list.Children.Add(new TextBlock { Text = "No upcoming reminders.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
            }
        }
        input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(input.Text))
            {
                _state.Reminders.Add(_state.ExpandedRepo.AddReminder(input.Text, DateTime.Now.AddMinutes(10)));
                input.Text = string.Empty;
                Refresh();
            }
        };
        Refresh();
        sp.Children.Add(input);
        sp.Children.Add(list);
        return sp;
    }

    private UIElement BuildWeatherWidget()
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var tempTxt = new TextBlock { FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
        var descTxt = new TextBlock { FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 8) };

        void Render()
        {
            var w = _state.LatestWeather;
            if (w is null) { tempTxt.Text = "Loading..."; return; }
            if (!w.Available) { tempTxt.Text = "Offline"; descTxt.Text = $"{w.City} — Weather unavailable"; return; }
            double t = _state.Config.Settings.UseFahrenheit ? (w.TempC * 9 / 5) + 32 : w.TempC;
            string unit = _state.Config.Settings.UseFahrenheit ? "°F" : "°C";
            tempTxt.Text = $"{t:F1}{unit}  {w.Condition}";
            descTxt.Text = $"{w.City} • Humidity {w.Humidity}% • Wind {w.WindKmh:F0} km/h";
        }
        Render();
        SubscribeData(sp, Render);

        sp.Children.Add(tempTxt);
        sp.Children.Add(descTxt);
        sp.Children.Add(GlassBtn("↻ Refresh", async () => await _state.RefreshWeatherAsync()));
        return sp;
    }

    private UIElement BuildActivityReportWidget()
    {
        var sp = new StackPanel();
        var txt = new TextBlock { FontSize = 12.5, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, LineHeight = 20 };
        void Refresh()
        {
            int done = _state.Tasks.Count(t => t.IsCompleted);
            int total = _state.Tasks.Count;
            txt.Text = $"✓ Tasks: {done}/{total}\n💧 Water: {_state.TodayHydrationMl} ml / {_state.Config.Settings.Hydration.DailyGoalMl} ml\n⏱ Focus Sessions: {_state.PomoCompletedToday}\n✦ Habits Done Today: {_state.Habits.Count(h => h.CompletedToday)}/{_state.Habits.Count}";
        }
        Refresh();
        SubscribeTick(sp, Refresh);
        sp.Children.Add(txt);
        return sp;
    }

    private UIElement BuildJournalWidget()
    {
        var sp = new StackPanel();
        var entry = _state.Journal.FirstOrDefault(j => j.DateKey == DateTime.Today.ToString("yyyy-MM-dd"))
                    ?? _state.ExpandedRepo.SaveJournalEntry(new JournalEntryModel { Title = $"Journal {DateTime.Today:MMM d}", Content = "" });
        if (!_state.Journal.Contains(entry)) _state.Journal.Insert(0, entry);

        var box = new TextBox
        {
            Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 110,
            VerticalContentAlignment = VerticalAlignment.Top,
            Text = entry.Content
        };
        box.TextChanged += (_, _) => { entry.Content = box.Text; _state.ExpandedRepo.SaveJournalEntry(entry); };
        sp.Children.Add(new TextBlock { Text = $"{entry.Title} ({entry.MoodTag})", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)), Margin = new Thickness(0, 0, 0, 6) });
        sp.Children.Add(box);
        return sp;
    }

    private UIElement BuildExpensesWidget()
    {
        var sp = new StackPanel();
        var summary = new TextBlock { FontSize = 13, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 6) };
        var titleBox = new TextBox { Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"), Margin = new Thickness(0, 0, 0, 6), ToolTip = "Item e.g. Coffee 4.50 + Enter" };

        void Refresh()
        {
            decimal inc = _state.Expenses.Where(x => x.IsIncome).Sum(x => x.Amount);
            decimal exp = _state.Expenses.Where(x => !x.IsIncome).Sum(x => x.Amount);
            string cur = _state.Config.Settings.CurrencySymbol;
            summary.Text = $"Spent: {cur}{exp:F2} • Income: {cur}{inc:F2}";
        }
        titleBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || string.IsNullOrWhiteSpace(titleBox.Text)) return;
            var parts = titleBox.Text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && decimal.TryParse(parts[^1], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amt))
            {
                string label = string.Join(' ', parts[..^1]);
                _state.Expenses.Insert(0, _state.ExpandedRepo.AddExpense(label, Math.Abs(amt), amt < 0));
                titleBox.Text = string.Empty;
                Refresh();
            }
        };
        Refresh();
        sp.Children.Add(summary);
        sp.Children.Add(titleBox);
        sp.Children.Add(GlassBtn("Export CSV", () =>
        {
            var dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "prism_expenses.csv" };
            if (dlg.ShowDialog() == true) _state.ExpandedRepo.ExportExpensesCsv(dlg.FileName);
        }));
        return sp;
    }

    private UIElement BuildDailyGoalsWidget()
    {
        var sp = new StackPanel();
        if (_state.Goals.Count == 0)
        {
            _state.Goals.Add(_state.ExpandedRepo.AddDailyGoal("Deep Work", 4, "hrs"));
        }
        foreach (var g in _state.Goals.Take(3))
        {
            var txt = new TextBlock { Text = $"{g.Title}: {g.CurrentValue}/{g.TargetValue} {g.Unit}", FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            row.Children.Add(txt);
            row.Children.Add(SmallGlassBtn("+1", () =>
            {
                g.CurrentValue += 1;
                _state.ExpandedRepo.UpdateGoalProgress(g.Id, g.CurrentValue);
                txt.Text = $"{g.Title}: {g.CurrentValue}/{g.TargetValue} {g.Unit}";
            }));
            sp.Children.Add(row);
        }
        return sp;
    }

    private UIElement BuildFocusModeWidget()
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock { Text = "Switch to distraction-free Focus layout or dim surroundings.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
        sp.Children.Add(AccentBtn("Open Productivity Page", () => _switchPage("productivity")));
        return sp;
    }

    private UIElement BuildSystemOrUtilityWidget(string widgetId) => widgetId switch
    {
        "system_monitor" => BuildSystemMonitorWidget(),
        "battery" => BuildBatteryWidget(),
        "brightness" => BuildBrightnessWidget(),
        "network_speed" => BuildNetworkWidget(),
        "storage" => BuildStorageWidget(),
        "temperature" => BuildTemperatureWidget(),
        "system_controls" => BuildQuickSystemControlsWidget(),
        "power_controls" => BuildPowerControlsWidget(),
        "world_clock" => BuildWorldClockWidget(),
        "stopwatch" => BuildStopwatchWidget(),
        "multi_timers" => BuildMultiTimersWidget(),
        "password_gen" => BuildPasswordGenWidget(),
        "unit_converter" => BuildUnitConverterWidget(),
        "color_picker" => BuildColorPickerWidget(),
        "screenshot" => BuildScreenshotWidget(),
        "app_launcher" => BuildAppLauncherWidget(),
        "quick_actions" => BuildQuickActionsWidget(),
        "clipboard" => BuildClipboardWidget(),
        "calculator" => BuildCalculatorWidget(),
        "screen_time" => BuildScreenTimeWidget(),
        "folders" => BuildFoldersWidget(),
        "recent_files" => BuildRecentFilesWidget(),
        "file_shelf" => BuildFileShelfWidget(),
        "break_reminders" => BuildBreakRemindersWidget(),
        "notifications" => BuildNotificationsWidget(),
        _ => BuildCustomTileWidget()
    };

    private UIElement BuildSystemMonitorWidget()
    {
        var sp = new StackPanel();
        var cpuTxt = new TextBlock { FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) };
        var ramTxt = new TextBlock { FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) };
        var gpuInfo = _state.Hardware.GetGpuAndThermalInfo();
        var gpuTxt = new TextBlock { Text = $"GPU: {gpuInfo.GpuName}", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), TextTrimming = TextTrimming.CharacterEllipsis };

        SubscribeTick(sp, () =>
        {
            var m = _state.LatestMetrics;
            if (m is null) return;
            cpuTxt.Text = $"CPU: {m.CpuPercent:F0}%";
            ramTxt.Text = $"RAM: {m.RamUsedGb:F1} / {m.RamTotalGb:F1} GB ({m.RamPercent:F0}%)";
        });
        sp.Children.Add(cpuTxt);
        sp.Children.Add(ramTxt);
        sp.Children.Add(gpuTxt);
        return sp;
    }

    private UIElement BuildBatteryWidget()
    {
        var txt = new TextBlock { FontSize = 13.5, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        SubscribeTick(txt, () =>
        {
            var m = _state.LatestMetrics;
            if (m is null) return;
            txt.Text = m.HasBattery
                ? $"🔋 {m.BatteryPercent}% {(m.IsCharging ? "⚡ Charging" : "Discharging")}"
                : "🔌 AC Desktop Power (No Battery)";
        });
        return txt;
    }

    private UIElement BuildBrightnessWidget()
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var (level, supported) = _state.Hardware.GetBrightness();
        if (!supported)
        {
            sp.Children.Add(new TextBlock { Text = "Hardware brightness unavailable on this display (external/desktop monitor without WMI/DDC-CI).", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), TextWrapping = TextWrapping.Wrap });
            return sp;
        }
        var txt = new TextBlock { Text = $"Display Brightness: {level}%", FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 6) };
        var sl = new Slider { Minimum = 5, Maximum = 100, Value = level, Style = (Style)Application.Current.FindResource("SpatialSliderStyle") };
        sl.ValueChanged += (_, _) =>
        {
            int v = (int)Math.Round(sl.Value);
            _state.Hardware.SetBrightness(v);
            txt.Text = $"Display Brightness: {v}%";
        };
        sp.Children.Add(txt);
        sp.Children.Add(sl);
        return sp;
    }

    private UIElement BuildNetworkWidget()
    {
        var txt = new TextBlock { FontSize = 12.5, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap };
        SubscribeTick(txt, () =>
        {
            var m = _state.LatestMetrics;
            if (m is null) return;
            txt.Text = $"{m.ActiveNetworkName}\n↓ {m.DownloadKBps:F1} KB/s   ↑ {m.UploadKBps:F1} KB/s";
        });
        return txt;
    }

    private UIElement BuildStorageWidget()
    {
        var sp = new StackPanel();
        foreach (var d in _state.Hardware.GetStorageDrives().Take(3))
        {
            sp.Children.Add(new TextBlock { Text = $"{d.Name} ({d.Label}): {d.UsedGb}/{d.TotalGb} GB ({d.UsedPercent}%)", FontSize = 11.5, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            sp.Children.Add(new ProgressBar { Value = d.UsedPercent, Maximum = 100, Height = 5, Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248)), BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 0, 6) });
        }
        return sp;
    }

    private UIElement BuildTemperatureWidget()
    {
        var info = _state.Hardware.GetGpuAndThermalInfo();
        string text = info.CpuTempCelsius.HasValue
            ? $"🌡 CPU Thermal Zone: {info.CpuTempCelsius:F1}°C"
            : $"🌡 Sensors: {info.TempStatus}";
        return new TextBlock { Text = text, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)), TextWrapping = TextWrapping.Wrap };
    }

    private UIElement BuildQuickSystemControlsWidget()
    {
        var wrap = new WrapPanel();
        wrap.Children.Add(GlassBtn("Wi-Fi", () => SystemUtilitiesService.OpenWindowsSettings("ms-settings:network-wifi")));
        wrap.Children.Add(GlassBtn("Bluetooth", () => SystemUtilitiesService.OpenWindowsSettings("ms-settings:bluetooth")));
        wrap.Children.Add(GlassBtn("Night Light", () => SystemUtilitiesService.OpenWindowsSettings("ms-settings:nightlight")));
        wrap.Children.Add(GlassBtn("Display", () => SystemUtilitiesService.OpenWindowsSettings("ms-settings:display")));
        wrap.Children.Add(GlassBtn("Sound", () => SystemUtilitiesService.OpenWindowsSettings("ms-settings:sound")));
        return wrap;
    }

    private UIElement BuildPowerControlsWidget()
    {
        var wrap = new WrapPanel();
        wrap.Children.Add(GlassBtn("🔒 Lock", () => SystemUtilitiesService.ExecutePowerAction("Lock")));
        wrap.Children.Add(GlassBtn("🌙 Sleep", () => SystemUtilitiesService.ExecutePowerAction("Sleep")));
        wrap.Children.Add(GlassBtn("↻ Restart", () =>
        {
            if (MessageBox.Show("Restart Windows now?", "Confirm Restart", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                SystemUtilitiesService.ExecutePowerAction("Restart");
        }));
        wrap.Children.Add(GlassBtn("⏻ Shut Down", () =>
        {
            if (MessageBox.Show("Shut down Windows now?", "Confirm Shut Down", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                SystemUtilitiesService.ExecutePowerAction("Shutdown");
        }));
        return wrap;
    }

    private UIElement BuildWorldClockWidget()
    {
        var txt = new TextBlock { FontSize = 12.5, Foreground = Brushes.White, LineHeight = 20 };
        void Refresh()
        {
            var utc = DateTime.UtcNow;
            var ny = TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time"));
            var lon = TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time"));
            var tok = TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById("Tokyo Standard Time"));
            txt.Text = $"New York: {ny:HH:mm}\nLondon: {lon:HH:mm}\nTokyo: {tok:HH:mm}";
        }
        Refresh();
        SubscribeTick(txt, Refresh);
        return txt;
    }

    private UIElement BuildStopwatchWidget()
    {
        var sp = new StackPanel();
        var txt = new TextBlock { FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 8) };
        void Refresh() => txt.Text = _state.StopwatchElapsed.ToString(@"hh\:mm\:ss");
        Refresh();
        SubscribeTick(sp, Refresh);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(AccentBtn("Start/Pause", () =>
        {
            _state.StopwatchRunning = !_state.StopwatchRunning;
            _state.StopwatchLastTickUtc = DateTime.UtcNow;
        }));
        row.Children.Add(GlassBtn("Reset", () => { _state.StopwatchRunning = false; _state.StopwatchElapsed = TimeSpan.Zero; Refresh(); }));
        sp.Children.Add(txt);
        sp.Children.Add(row);
        return sp;
    }

    private UIElement BuildMultiTimersWidget()
    {
        var sp = new StackPanel();
        void Refresh()
        {
            sp.Children.Clear();
            foreach (var t in _state.MultiTimers)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
                row.Children.Add(new TextBlock { Text = $"{t.Name}: {t.RemainingSeconds / 60:D2}:{t.RemainingSeconds % 60:D2}", FontSize = 12, Foreground = Brushes.White, Width = 145, VerticalAlignment = VerticalAlignment.Center });
                row.Children.Add(SmallGlassBtn(t.IsRunning ? "Pause" : "Start", () => { t.IsRunning = !t.IsRunning; t.LastTickUtc = DateTime.UtcNow; Refresh(); }));
                row.Children.Add(SmallGlassBtn("Reset", () => { t.IsRunning = false; t.RemainingSeconds = t.DurationSeconds; Refresh(); }));
                sp.Children.Add(row);
            }
        }
        Refresh();
        SubscribeTick(sp, Refresh);
        return sp;
    }

    private UIElement BuildPasswordGenWidget()
    {
        var sp = new StackPanel();
        var outTxt = new TextBox { Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"), IsReadOnly = true, Text = PasswordGeneratorService.GeneratePassword(), Margin = new Thickness(0, 0, 0, 8) };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(AccentBtn("Generate", () => outTxt.Text = PasswordGeneratorService.GeneratePassword()));
        row.Children.Add(GlassBtn("Passphrase", () => outTxt.Text = PasswordGeneratorService.GeneratePassphrase()));
        row.Children.Add(GlassBtn("Copy", () => Clipboard.SetText(outTxt.Text)));
        sp.Children.Add(outTxt);
        sp.Children.Add(row);
        return sp;
    }

    private UIElement BuildUnitConverterWidget()
    {
        var sp = new StackPanel();
        var input = new TextBox { Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"), Text = "10", Margin = new Thickness(0, 0, 0, 6) };
        var outTxt = new TextBlock { Text = "10 km = 6.2137 mi", FontSize = 12.5, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)) };
        input.TextChanged += (_, _) =>
        {
            if (double.TryParse(input.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double v))
            {
                double mi = UnitConverterService.Convert("Length", v, "km", "mi");
                double lb = UnitConverterService.Convert("Weight", v, "kg", "lb");
                double f = UnitConverterService.Convert("Temperature", v, "C", "F");
                outTxt.Text = $"{v} km = {mi:F2} mi | {v} kg = {lb:F2} lb | {v}°C = {f:F1}°F";
            }
        };
        sp.Children.Add(input);
        sp.Children.Add(outTxt);
        return sp;
    }

    private UIElement BuildColorPickerWidget()
    {
        var sp = new StackPanel();
        var txt = new TextBlock { Text = "Click Pick, then hover target & wait 2s", FontSize = 12, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 8) };
        sp.Children.Add(txt);
        sp.Children.Add(AccentBtn("Pick Screen Colour (2s)", async () =>
        {
            await Task.Delay(2000);
            var (hex, rgb, _) = SystemUtilitiesService.PickColorAtCursor();
            txt.Text = $"Picked: {hex} (RGB {rgb})";
            Clipboard.SetText(hex);
        }));
        return sp;
    }

    private UIElement BuildScreenshotWidget()
    {
        var sp = new StackPanel();
        var status = new TextBlock { Text = "Captures screen excluding PrismOverlay", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), Margin = new Thickness(0, 0, 0, 8) };
        sp.Children.Add(status);
        sp.Children.Add(AccentBtn("Capture Full Screen", () =>
        {
            var mon = SystemParameters.PrimaryScreenWidth;
            string? path = SystemUtilitiesService.CaptureFullMonitorScreenshot(0, 0, (int)SystemParameters.PrimaryScreenWidth, (int)SystemParameters.PrimaryScreenHeight);
            status.Text = path is not null ? $"Saved & copied: {Path.GetFileName(path)}" : "Capture failed";
        }));
        return sp;
    }

    private UIElement BuildAppLauncherWidget()
    {
        var wrap = new WrapPanel();
        foreach (var app in SystemUtilitiesService.DiscoverInstalledApps(6))
        {
            wrap.Children.Add(GlassBtn(app.Name, () =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo(app.FullPath) { UseShellExecute = true });
                    if (_state.Config.Settings.HideAfterAppLaunch) _hideOverlay();
                }
                catch { /* ignore */ }
            }));
        }
        return wrap;
    }

    private UIElement BuildQuickActionsWidget()
    {
        var wrap = new WrapPanel();
        wrap.Children.Add(AccentBtn("▶ Study Session", () =>
        {
            _state.PomoDurationSec = 25 * 60;
            _state.PomoRemainingSec = _state.PomoDurationSec;
            _state.PomoRunning = true;
            _state.PomoLastTickUtc = DateTime.UtcNow;
            _switchPage("productivity");
        }));
        wrap.Children.Add(GlassBtn("🎧 Media Page", () => _switchPage("media")));
        return wrap;
    }

    private UIElement BuildClipboardWidget()
    {
        var sp = new StackPanel();
        void Refresh()
        {
            sp.Children.Clear();
            if (_state.ClipboardHistory.Count == 0)
            {
                sp.Children.Add(new TextBlock { Text = "Copy text anywhere to build history.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
                return;
            }
            foreach (var item in _state.ClipboardHistory.Take(4))
            {
                string preview = item.Length > 42 ? item[..42] + "..." : item;
                sp.Children.Add(GlassBtn(preview.Replace('\n', ' '), () => Clipboard.SetText(item)));
            }
        }
        Refresh();
        SubscribeData(sp, Refresh);
        return sp;
    }

    private UIElement BuildCalculatorWidget()
    {
        var sp = new StackPanel();
        var box = new TextBox { Style = (Style)Application.Current.FindResource("GlassTextBoxStyle"), Margin = new Thickness(0, 0, 0, 6), ToolTip = "e.g. (12*5)+sqrt(81)" };
        var resTxt = new TextBlock { Text = "= 0", FontSize = 15, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)) };
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                var (_, res) = SafeCalculator.Evaluate(box.Text);
                resTxt.Text = $"= {res}";
            }
        };
        sp.Children.Add(box);
        sp.Children.Add(resTxt);
        return sp;
    }

    private UIElement BuildScreenTimeWidget()
    {
        var sp = new StackPanel();
        var txt = new TextBlock { FontSize = 12, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap };
        void Refresh()
        {
            if (!_state.Config.Settings.ScreenTimeMonitoringEnabled)
            {
                txt.Text = "Opt-in Screen Time is OFF. Enable in Settings > Privacy.";
                return;
            }
            var top = _state.ScreenTimeSeconds.OrderByDescending(kv => kv.Value).Take(3)
                .Select(kv => $"{kv.Key}: {kv.Value / 60}m {kv.Value % 60}s");
            txt.Text = top.Any() ? string.Join("\n", top) : "Tracking active foreground apps...";
        }
        Refresh();
        SubscribeTick(sp, Refresh);
        sp.Children.Add(txt);
        return sp;
    }

    private UIElement BuildFoldersWidget()
    {
        var wrap = new WrapPanel();
        string[] paths =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads",
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
        ];
        foreach (string p in paths)
        {
            if (Directory.Exists(p))
            {
                wrap.Children.Add(GlassBtn($"📁 {Path.GetFileName(p)}", () => Process.Start(new ProcessStartInfo(p) { UseShellExecute = true })));
            }
        }
        return wrap;
    }

    private UIElement BuildRecentFilesWidget()
    {
        var sp = new StackPanel();
        foreach (var f in SystemUtilitiesService.GetWindowsRecentFiles(4))
        {
            sp.Children.Add(GlassBtn($"📄 {f.Name}", () =>
            {
                try { Process.Start(new ProcessStartInfo(f.FullPath) { UseShellExecute = true }); } catch { /* ignore */ }
            }));
        }
        return sp;
    }

    private UIElement BuildFileShelfWidget()
    {
        var border = new Border
        {
            AllowDrop = true,
            MinHeight = 70,
            CornerRadius = new CornerRadius(12),
            Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
            Padding = new Thickness(10)
        };
        var txt = new TextBlock { Text = "Drop files here to pin temporary references", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), TextWrapping = TextWrapping.Wrap };
        border.Child = txt;
        border.Drop += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                foreach (var f in files)
                {
                    if (!_state.FileShelf.Contains(f)) _state.FileShelf.Add(f);
                }
                txt.Text = string.Join("\n", _state.FileShelf.Take(4).Select(Path.GetFileName));
            }
        };
        return border;
    }

    private UIElement BuildBreakRemindersWidget()
    {
        return new TextBlock
        {
            Text = _state.Config.Settings.BreakRemindersEnabled
                ? $"🧘 Break reminder every {_state.Config.Settings.BreakReminderIntervalMinutes}m"
                : "🧘 Break reminders paused (configure in Settings > Productivity)",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
            TextWrapping = TextWrapping.Wrap
        };
    }

    private UIElement BuildNotificationsWidget()
    {
        var sp = new StackPanel();
        void Refresh()
        {
            sp.Children.Clear();
            if (_state.Notifications.Count == 0)
            {
                sp.Children.Add(new TextBlock { Text = "No notifications yet.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
                return;
            }
            foreach (var n in _state.Notifications.Take(4))
            {
                sp.Children.Add(new TextBlock { Text = $"🔔 {n.Title}: {n.Message}", FontSize = 11.5, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 4) });
            }
        }
        Refresh();
        SubscribeTick(sp, Refresh);
        return sp;
    }

    private UIElement BuildCustomTileWidget()
    {
        return new TextBlock
        {
            Text = "“Focus on what moves the needle today.”",
            FontSize = 13,
            FontStyle = FontStyles.Italic,
            Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
    }
}
