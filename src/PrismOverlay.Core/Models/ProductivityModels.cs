namespace PrismOverlay.Core.Models;

public enum TaskPriority { Low = 0, Medium = 1, High = 2 }

public sealed class TaskItemModel
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTime? DueDate { get; set; }
    public string Category { get; set; } = "General";
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }
}

public sealed class NoteItemModel
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#38BDF8";
    public bool IsPinned { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public sealed class WaterDayModel
{
    public string DateKey { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    public int Glasses { get; set; }
    public int GoalGlasses { get; set; } = 8;
    public int GlassMl { get; set; } = 250;
    public int TotalMl => Glasses * GlassMl;
    public int GoalMl => GoalGlasses * GlassMl;
    public double Progress => GoalGlasses > 0 ? Math.Clamp((double)Glasses / GoalGlasses, 0.0, 1.0) : 0.0;
}

public sealed class FavouriteLinkModel
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Category { get; set; } = "Web";
    public string IconGlyph { get; set; } = "🌐";
}

public sealed class CountdownItemModel
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime TargetDate { get; set; }
    public string ColorHex { get; set; } = "#A855F7";
}
