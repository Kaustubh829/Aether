using System.IO;
using System.Windows.Media.Imaging;
using Windows.Media.Control;

namespace PrismOverlay.Platform.Media;

public sealed record MediaSnapshot(
    bool HasSession,
    string Title,
    string Artist,
    string Album,
    string SourceApp,
    bool IsPlaying,
    bool CanPlayPause,
    bool CanNext,
    bool CanPrevious,
    bool CanSeek,
    TimeSpan Position,
    TimeSpan Duration,
    BitmapImage? Thumbnail);

/// <summary>
/// Integrates with Windows GlobalSystemMediaTransportControlsSessionManager (SMTC)
/// to read real playback metadata, album art, timeline position/duration, and send playback/seek commands.
/// </summary>
public sealed class WindowsMediaService
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private string? _cachedArtKey;
    private BitmapImage? _cachedArtBitmap;

    public async Task<MediaSnapshot> GetCurrentMediaAsync()
    {
        try
        {
            _manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var session = _manager.GetCurrentSession();
            if (session is null)
            {
                return new MediaSnapshot(
                    false, "Nothing Playing", "Play media in Brave, Spotify, or Windows", "", "",
                    false, false, false, false, false, TimeSpan.Zero, TimeSpan.Zero, null);
            }

            var props = await session.TryGetMediaPropertiesAsync();
            var playback = session.GetPlaybackInfo();
            var timeline = session.GetTimelineProperties();
            bool isPlaying = playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

            TimeSpan duration = timeline.EndTime > timeline.StartTime
                ? timeline.EndTime - timeline.StartTime
                : TimeSpan.Zero;

            TimeSpan position = timeline.Position - timeline.StartTime;
            if (isPlaying && duration > TimeSpan.Zero && timeline.LastUpdatedTime != default)
            {
                var elapsed = DateTimeOffset.UtcNow - timeline.LastUpdatedTime;
                if (elapsed.TotalSeconds is > 0 and < 300)
                {
                    position += elapsed;
                }
            }
            if (position < TimeSpan.Zero) position = TimeSpan.Zero;
            if (duration > TimeSpan.Zero && position > duration) position = duration;

            string artKey = $"{props.Title}|{props.Artist}|{props.AlbumTitle}";
            BitmapImage? thumbImage = null;
            if (artKey == _cachedArtKey && _cachedArtBitmap is not null)
            {
                thumbImage = _cachedArtBitmap;
            }
            else if (props.Thumbnail is not null)
            {
                try
                {
                    using var stream = await props.Thumbnail.OpenReadAsync();
                    using var mem = new MemoryStream();
                    await stream.AsStreamForRead().CopyToAsync(mem);
                    mem.Position = 0;

                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = mem;
                    bmp.EndInit();
                    bmp.Freeze();
                    thumbImage = bmp;
                    _cachedArtKey = artKey;
                    _cachedArtBitmap = bmp;
                }
                catch
                {
                    // Thumbnail optional
                }
            }

            return new MediaSnapshot(
                HasSession: true,
                Title: string.IsNullOrWhiteSpace(props.Title) ? "Untitled Media" : props.Title,
                Artist: string.IsNullOrWhiteSpace(props.Artist) ? session.SourceAppUserModelId : props.Artist,
                Album: props.AlbumTitle ?? "",
                SourceApp: session.SourceAppUserModelId ?? "",
                IsPlaying: isPlaying,
                CanPlayPause: playback.Controls.IsPlayEnabled || playback.Controls.IsPauseEnabled,
                CanNext: playback.Controls.IsNextEnabled,
                CanPrevious: playback.Controls.IsPreviousEnabled,
                CanSeek: duration > TimeSpan.Zero,
                Position: position,
                Duration: duration,
                Thumbnail: thumbImage);
        }
        catch
        {
            return new MediaSnapshot(
                false, "Nothing Playing", "Media session unavailable", "", "",
                false, false, false, false, false, TimeSpan.Zero, TimeSpan.Zero, null);
        }
    }

    public async Task TogglePlayPauseAsync()
    {
        var session = _manager?.GetCurrentSession();
        if (session is not null) await session.TryTogglePlayPauseAsync();
    }

    public async Task NextAsync()
    {
        var session = _manager?.GetCurrentSession();
        if (session is not null) await session.TrySkipNextAsync();
    }

    public async Task PreviousAsync()
    {
        var session = _manager?.GetCurrentSession();
        if (session is not null) await session.TrySkipPreviousAsync();
    }

    public async Task SeekAsync(TimeSpan targetPosition)
    {
        var session = _manager?.GetCurrentSession();
        if (session is null) return;
        var timeline = session.GetTimelineProperties();
        long ticks = (timeline.StartTime + targetPosition).Ticks;
        await session.TryChangePlaybackPositionAsync(ticks);
    }
}
