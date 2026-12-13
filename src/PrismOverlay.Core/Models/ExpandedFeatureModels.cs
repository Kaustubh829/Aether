namespace PrismOverlay.Core.Models;

public sealed class HabitItemModel
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = "✦";
    public string ColorHex { get; set; } = "#38BDF8";
    public int Streak { get; set; }
    public string? LastCompletedDateKey { get; set; }
    public bool CompletedToday => LastCompletedDateKey == DateTime.Today.ToString("yyyy-MM-dd");
}

public sealed class JournalEntryModel
{
    public long Id { get; set; }
    public string DateKey { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string MoodTag { get; set; } = "Calm";
    public bool IsPinned { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public sealed class ExpenseEntryModel
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool IsIncome { get; set; }
    public string Category { get; set; } = "General";
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

public sealed class DailyGoalModel
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public double CurrentValue { get; set; }
    public double TargetValue { get; set; } = 1;
    public string Unit { get; set; } = "hrs";
    public double Progress => TargetValue > 0 ? Math.Clamp(CurrentValue / TargetValue, 0.0, 1.0) : 0.0;
}

public sealed class ReminderItemModel
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime TriggerAt { get; set; } = DateTime.Now.AddHours(1);
    public bool IsCompleted { get; set; }
    public bool IsFired { get; set; }
}

public sealed class NotificationRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Category { get; set; } = "System";
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public bool IsRead { get; set; }
}

public sealed class QuickActionModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = "⚡";
    public string ActionType { get; set; } = "OpenUrl"; // OpenUrl, StartPomodoro, SetVolume, SwitchPage
    public string Target { get; set; } = string.Empty;
}

public sealed class NamedTimerModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Timer";
    public int DurationSeconds { get; set; } = 300;
    public int RemainingSeconds { get; set; } = 300;
    public bool IsRunning { get; set; }
    public DateTime LastTickUtc { get; set; }
}
