namespace PrismOverlay.Core.Models;

public enum WidgetSize
{
    ExtraSmall,
    Small,
    Medium,
    Large,
    ExtraLarge,
    Wide,
    Tall,
    Expanded
}

public enum WidgetCategory
{
    Productivity,
    MediaAndAudio,
    SystemAndHardware,
    PersonalAndPlanning,
    Utilities
}

public sealed record WidgetDefinition(
    string Id,
    int FeatureNumber,
    string Name,
    string Description,
    WidgetCategory Category,
    string Icon,
    WidgetSize DefaultSize,
    bool AllowMultiple,
    string ImplementationStatus);

public sealed class WidgetInstanceConfig
{
    public string InstanceId { get; set; } = Guid.NewGuid().ToString("N");
    public string WidgetId { get; set; } = string.Empty;
    public WidgetSize Size { get; set; } = WidgetSize.Medium;
    public int Order { get; set; }
    public string? CustomTitle { get; set; }
    public double? OpacityOverride { get; set; }
    public bool IsVisible { get; set; } = true;
}

public sealed class DashboardPageConfig
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = "◈";
    public int Order { get; set; }
    public List<WidgetInstanceConfig> Widgets { get; set; } = [];
}

public sealed class WorkspaceConfig
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ThemeKind? ThemeOverride { get; set; }
    public List<DashboardPageConfig> Pages { get; set; } = [];
}
