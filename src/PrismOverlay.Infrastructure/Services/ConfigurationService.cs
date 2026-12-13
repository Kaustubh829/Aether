using System.IO;
using System.Text.Json;
using PrismOverlay.Core.Models;
using PrismOverlay.Core.Services;
using PrismOverlay.Infrastructure.Database;

namespace PrismOverlay.Infrastructure.Services;

/// <summary>
/// Centralized configuration, layout, theme preset, and backup manager backed by SQLite.
/// </summary>
public sealed class ConfigurationService
{
    private const string SettingsKey = "AppSettings_v2";
    private const string PagesKey = "DashboardPages_v2";
    private const string PresetsKey = "CustomThemes_v2";

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private readonly ProductivityRepository _repo;
    private System.Threading.Timer? _debounceSaveTimer;

    public AppSettingsModel Settings { get; private set; }
    public List<DashboardPageConfig> Pages { get; private set; }
    public List<CustomThemePreset> CustomThemes { get; private set; }

    public event EventHandler? SettingsChanged;

    public ConfigurationService(ProductivityRepository repo)
    {
        _repo = repo;
        Settings = LoadOrDefault(SettingsKey, () => new AppSettingsModel());
        Pages = LoadOrDefault(PagesKey, WidgetRegistry.CreateDefaultPages);
        if (Pages.Count == 0) Pages = WidgetRegistry.CreateDefaultPages();
        CustomThemes = LoadOrDefault(PresetsKey, () => new List<CustomThemePreset>());
    }

    public void SaveSettings()
    {
        _debounceSaveTimer?.Dispose();
        _repo.SetSetting(SettingsKey, JsonSerializer.Serialize(Settings, JsonOpts));
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ReplaceSettings(AppSettingsModel settings)
    {
        Settings = settings;
        SaveSettings();
    }

    /// <summary>
    /// Coalesces rapid slider/color adjustments so SQLite writes never block the UI thread during dragging.
    /// </summary>
    public void SaveSettingsDebounced(int delayMs = 350)
    {
        _debounceSaveTimer?.Dispose();
        _debounceSaveTimer = new System.Threading.Timer(_ =>
        {
            _repo.SetSetting(SettingsKey, JsonSerializer.Serialize(Settings, JsonOpts));
        }, null, delayMs, Timeout.Infinite);
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SavePages()
    {
        _repo.SetSetting(PagesKey, JsonSerializer.Serialize(Pages, JsonOpts));
    }

    public void SaveCustomThemes()
    {
        _repo.SetSetting(PresetsKey, JsonSerializer.Serialize(CustomThemes, JsonOpts));
    }

    public void ResetAllSettingsKeepData()
    {
        Settings = new AppSettingsModel();
        SaveSettings();
    }

    public void ResetOverviewTo20Defaults()
    {
        var defaults = WidgetRegistry.CreateDefaultPages();
        var overviewDefault = defaults.First(p => p.Id == "overview");
        var existing = Pages.FirstOrDefault(p => p.Id == "overview");
        if (existing is not null)
        {
            existing.Widgets = overviewDefault.Widgets;
        }
        else
        {
            Pages.Insert(0, overviewDefault);
        }
        SavePages();
    }

    public string ExportBackupJson()
    {
        var bundle = new
        {
            ExportedAt = DateTime.UtcNow,
            Settings,
            Pages,
            CustomThemes,
            Tasks = _repo.GetTasks(),
            Notes = _repo.GetNotes(),
            Links = _repo.GetLinks(),
            Water = _repo.GetTodayWater()
        };
        return JsonSerializer.Serialize(bundle, JsonOpts);
    }

    public void ExportBackupToFile(string filePath)
    {
        File.WriteAllText(filePath, ExportBackupJson());
    }

    public bool ImportSettingsFromFile(string filePath)
    {
        try
        {
            string json = File.ReadAllText(filePath);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Settings", out var settingsEl))
            {
                var imported = settingsEl.Deserialize<AppSettingsModel>(JsonOpts);
                if (imported is not null)
                {
                    Settings = imported;
                    SaveSettings();
                }
            }
            if (doc.RootElement.TryGetProperty("Pages", out var pagesEl))
            {
                var importedPages = pagesEl.Deserialize<List<DashboardPageConfig>>(JsonOpts);
                if (importedPages is { Count: > 0 })
                {
                    Pages = importedPages;
                    SavePages();
                }
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    private T LoadOrDefault<T>(string key, Func<T> factory)
    {
        try
        {
            string? json = _repo.GetSetting(key);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var obj = JsonSerializer.Deserialize<T>(json, JsonOpts);
                if (obj is not null) return obj;
            }
        }
        catch
        {
            // Fall back to factory defaults on corrupt JSON
        }
        return factory();
    }
}
