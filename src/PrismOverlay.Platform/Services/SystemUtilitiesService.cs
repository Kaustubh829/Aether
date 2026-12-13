using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PrismOverlay.Platform.Interop;

namespace PrismOverlay.Platform.Services;

public sealed record AppShortcutInfo(string Name, string FullPath);
public sealed record WeatherSnapshot(bool Available, string City, double TempC, double FeelsLikeC, int Humidity, double WindKmh, string Condition, string Sunrise, string Sunset, string ErrorMessage);

/// <summary>
/// Provides Windows utilities: Clipboard listener, Power actions, Settings deep links,
/// Screen Color Picker, Screenshot utility, App/Recent File discovery, and Open-Meteo Weather.
/// </summary>
public sealed class SystemUtilitiesService : IDisposable
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private WindowSubclassHelper? _subclass;
    private nint _hwnd;
    private int _handlerId;
    private bool _clipboardListening;

    public event EventHandler<string>? ClipboardTextCaptured;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(nint hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(nint hwnd);

    [DllImport("user32.dll")]
    private static extern bool LockWorkStation();

    [DllImport("powrprof.dll", SetLastError = true)]
    private static extern bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent);

    [DllImport("gdi32.dll")]
    private static extern uint GetPixel(nint hdc, int nXPos, int nYPos);

    public void InitializeClipboardListener(nint hwnd, WindowSubclassHelper subclass)
    {
        _hwnd = hwnd;
        _subclass = subclass;
        _handlerId = _subclass.AddHandler(OnMessage);
        _clipboardListening = AddClipboardFormatListener(_hwnd);
    }

    private bool OnMessage(uint msg, nint wParam, nint lParam)
    {
        if (msg == WM_CLIPBOARDUPDATE)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        ClipboardTextCaptured?.Invoke(this, text);
                    }
                }
            }
            catch
            {
                // Clipboard may be locked by another app briefly
            }
        }
        return false;
    }

    public static void OpenWindowsSettings(string uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch
        {
            // Ignore launch error
        }
    }

    public static void ExecutePowerAction(string action)
    {
        switch (action)
        {
            case "Lock":
                LockWorkStation();
                break;
            case "Sleep":
                SetSuspendState(false, false, false);
                break;
            case "Hibernate":
                SetSuspendState(true, false, false);
                break;
            case "Restart":
                Process.Start(new ProcessStartInfo("shutdown", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false });
                break;
            case "Shutdown":
                Process.Start(new ProcessStartInfo("shutdown", "/s /t 0") { CreateNoWindow = true, UseShellExecute = false });
                break;
            case "SignOut":
                Process.Start(new ProcessStartInfo("shutdown", "/l") { CreateNoWindow = true, UseShellExecute = false });
                break;
        }
    }

    public static (string Hex, string Rgb, Color Color) PickColorAtCursor()
    {
        if (!NativeMethods.GetCursorPos(out var pt))
            return ("#000000", "0, 0, 0", Colors.Black);

        nint dc = NativeMethods.GetDC(0);
        try
        {
            uint pixel = GetPixel(dc, pt.X, pt.Y);
            byte r = (byte)(pixel & 0xFF);
            byte g = (byte)((pixel >> 8) & 0xFF);
            byte b = (byte)((pixel >> 16) & 0xFF);
            return ($"#{r:X2}{g:X2}{b:X2}", $"{r}, {g}, {b}", Color.FromRgb(r, g, b));
        }
        finally
        {
            NativeMethods.ReleaseDC(0, dc);
        }
    }

    public static string? CaptureFullMonitorScreenshot(int x, int y, int width, int height, bool copyToClipboard = true, bool saveToFile = true)
    {
        nint screenDc = NativeMethods.GetDC(0);
        if (screenDc == 0) return null;

        nint memDc = NativeMethods.CreateCompatibleDC(screenDc);
        nint hBmp = NativeMethods.CreateCompatibleBitmap(screenDc, width, height);
        try
        {
            nint old = NativeMethods.SelectObject(memDc, hBmp);
            NativeMethods.BitBlt(memDc, 0, 0, width, height, screenDc, x, y, NativeMethods.SRCCOPY);
            NativeMethods.SelectObject(memDc, old);

            var bmpSource = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                hBmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());

            if (copyToClipboard)
            {
                Clipboard.SetImage(bmpSource);
            }

            if (saveToFile)
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Aether");
                Directory.CreateDirectory(folder);
                string file = Path.Combine(folder, $"Screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bmpSource));
                using var fs = File.Create(file);
                encoder.Save(fs);
                return file;
            }

            return "Clipboard";
        }
        finally
        {
            NativeMethods.DeleteObject(hBmp);
            NativeMethods.DeleteDC(memDc);
            NativeMethods.ReleaseDC(0, screenDc);
        }
    }

    public static List<AppShortcutInfo> DiscoverInstalledApps(int maxCount = 24)
    {
        var results = new List<AppShortcutInfo>();
        string[] roots =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
        ];

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string root in roots)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) continue;
            try
            {
                foreach (string lnk in Directory.EnumerateFiles(root, "*.lnk", SearchOption.AllDirectories))
                {
                    string name = Path.GetFileNameWithoutExtension(lnk);
                    if (name.Contains("Uninstall", StringComparison.OrdinalIgnoreCase)) continue;
                    if (seen.Add(name))
                    {
                        results.Add(new AppShortcutInfo(name, lnk));
                        if (results.Count >= maxCount) return results;
                    }
                }
            }
            catch
            {
                // Skip restricted subfolders
            }
        }
        return results;
    }

    public static List<AppShortcutInfo> GetWindowsRecentFiles(int maxCount = 12)
    {
        var list = new List<AppShortcutInfo>();
        string recentDir = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
        if (!Directory.Exists(recentDir)) return list;

        try
        {
            foreach (var fi in new DirectoryInfo(recentDir).GetFiles("*.lnk").OrderByDescending(f => f.LastWriteTime).Take(maxCount))
            {
                list.Add(new AppShortcutInfo(Path.GetFileNameWithoutExtension(fi.Name), fi.FullName));
            }
        }
        catch
        {
            // Ignore access errors
        }
        return list;
    }

    public static async Task<WeatherSnapshot> FetchWeatherAsync(string city, double lat, double lon)
    {
        try
        {
            string url = $"https://api.open-meteo.com/v1/forecast?latitude={lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&longitude={lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m&daily=sunrise,sunset&timezone=auto";
            string json = await Http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            var cur = doc.RootElement.GetProperty("current");
            double temp = cur.GetProperty("temperature_2m").GetDouble();
            double feels = cur.GetProperty("apparent_temperature").GetDouble();
            int hum = cur.GetProperty("relative_humidity_2m").GetInt32();
            double wind = cur.GetProperty("wind_speed_10m").GetDouble();
            int code = cur.GetProperty("weather_code").GetInt32();

            string sunrise = "--:--", sunset = "--:--";
            if (doc.RootElement.TryGetProperty("daily", out var daily))
            {
                if (daily.TryGetProperty("sunrise", out var sr) && sr.GetArrayLength() > 0)
                    sunrise = sr[0].GetString()?.Split('T').LastOrDefault() ?? "--:--";
                if (daily.TryGetProperty("sunset", out var ss) && ss.GetArrayLength() > 0)
                    sunset = ss[0].GetString()?.Split('T').LastOrDefault() ?? "--:--";
            }

            return new WeatherSnapshot(true, city, temp, feels, hum, wind, DecodeWmoCode(code), sunrise, sunset, "");
        }
        catch (Exception ex)
        {
            return new WeatherSnapshot(false, city, 0, 0, 0, 0, "Offline / Unavailable", "--:--", "--:--", ex.Message);
        }
    }

    private static string DecodeWmoCode(int code) => code switch
    {
        0 => "Clear Sky ☀",
        1 or 2 or 3 => "Partly Cloudy ⛅",
        45 or 48 => "Foggy 🌫",
        51 or 53 or 55 or 61 or 63 or 65 => "Rain 🌧",
        71 or 73 or 75 => "Snow ❄",
        95 or 96 or 99 => "Thunderstorm ⛈",
        _ => "Cloudy ☁"
    };

    public void Dispose()
    {
        if (_clipboardListening && _hwnd != 0)
        {
            RemoveClipboardFormatListener(_hwnd);
            _clipboardListening = false;
        }
        if (_handlerId != 0)
        {
            _subclass?.RemoveHandler(_handlerId);
        }
    }
}
