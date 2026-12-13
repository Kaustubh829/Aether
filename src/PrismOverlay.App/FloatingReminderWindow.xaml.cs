using System.Windows;
using PrismOverlay.App.Services;
using PrismOverlay.Core.Models;

namespace PrismOverlay.App;

public partial class FloatingReminderWindow : Window
{
    private readonly DashboardStateService _state;
    private readonly ReminderItemModel _reminder;

    public FloatingReminderWindow(DashboardStateService state, ReminderItemModel reminder)
    {
        _state = state;
        _reminder = reminder;

        InitializeComponent();
        TitleText.Text = reminder.Title;
        TimeText.Text = $"Scheduled: {reminder.TriggerAt:g}";

        var work = SystemParameters.WorkArea;
        Left = work.Right - Width - 16;
        Top = work.Bottom - 210;
    }

    private void Done_Click(object sender, RoutedEventArgs e)
    {
        _reminder.IsCompleted = true;
        var linkedTask = _state.Tasks.FirstOrDefault(t =>
            !t.IsCompleted && string.Equals(t.Title, _reminder.Title, StringComparison.OrdinalIgnoreCase));
        if (linkedTask is not null)
        {
            linkedTask.IsCompleted = true;
            _state.Repo.SetTaskCompleted(linkedTask.Id, true);
        }
        _state.NotifyDataChanged();
        Close();
    }

    private void Snooze_Click(object sender, RoutedEventArgs e)
    {
        int mins = Math.Max(1, _state.Config.Settings.Medicine.SnoozeMinutes);
        _state.Reminders.Add(_state.ExpandedRepo.AddReminder(_reminder.Title, DateTime.Now.AddMinutes(mins)));
        _state.NotifyDataChanged();
        Close();
    }

    private void Tomorrow_Click(object sender, RoutedEventArgs e)
    {
        var tomorrow = DateTime.Today.AddDays(1).AddHours(9);
        _state.Reminders.Add(_state.ExpandedRepo.AddReminder(_reminder.Title, tomorrow));
        var linkedTask = _state.Tasks.FirstOrDefault(t =>
            !t.IsCompleted && string.Equals(t.Title, _reminder.Title, StringComparison.OrdinalIgnoreCase));
        if (linkedTask is not null)
        {
            linkedTask.DueDate = tomorrow;
            _state.Repo.UpdateTaskDueDate(linkedTask.Id, tomorrow);
        }
        _state.NotifyDataChanged();
        Close();
    }

    private void Dismiss_Click(object sender, RoutedEventArgs e)
    {
        if (_state.Config.Settings.ReminderFollowUpPromptEnabled && FollowUpPanel.Visibility != Visibility.Visible)
        {
            PrimaryActions.Visibility = Visibility.Collapsed;
            FollowUpPanel.Visibility = Visibility.Visible;
            return;
        }
        Close();
    }

    private void DismissAnyway_Click(object sender, RoutedEventArgs e) => Close();
}
