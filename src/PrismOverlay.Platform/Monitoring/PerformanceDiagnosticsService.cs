using System.Diagnostics;
using System.Windows.Media;

namespace PrismOverlay.Platform.Monitoring;

public sealed record PerformanceDiagnosticsSnapshot(
    double CurrentFps,
    double AverageFrameMs,
    double P95FrameMs,
    double ProcessCpuPercent,
    double MemoryMb,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections);

/// <summary>
/// Measures real WPF frame pacing (CompositionTarget.Rendering) and process CPU/memory/GC metrics.
/// </summary>
public sealed class PerformanceDiagnosticsService : IDisposable
{
    private readonly Stopwatch _frameWatch = Stopwatch.StartNew();
    private readonly double[] _frameSamples = new double[60];
    private int _sampleIndex;
    private int _sampleCount;
    private double _lastFrameTimestampMs;
    private bool _trackingFrames;

    private TimeSpan _prevCpuTime = Process.GetCurrentProcess().TotalProcessorTime;
    private DateTime _prevSampleUtc = DateTime.UtcNow;

    public void StartFrameTracking()
    {
        if (_trackingFrames) return;
        _trackingFrames = true;
        _lastFrameTimestampMs = _frameWatch.Elapsed.TotalMilliseconds;
        CompositionTarget.Rendering += OnCompositionRendering;
    }

    public void StopFrameTracking()
    {
        if (!_trackingFrames) return;
        _trackingFrames = false;
        CompositionTarget.Rendering -= OnCompositionRendering;
    }

    private void OnCompositionRendering(object? sender, EventArgs e)
    {
        double nowMs = _frameWatch.Elapsed.TotalMilliseconds;
        double delta = nowMs - _lastFrameTimestampMs;
        _lastFrameTimestampMs = nowMs;

        if (delta is > 0.5 and < 500.0)
        {
            _frameSamples[_sampleIndex] = delta;
            _sampleIndex = (_sampleIndex + 1) % _frameSamples.Length;
            if (_sampleCount < _frameSamples.Length) _sampleCount++;
        }
    }

    public PerformanceDiagnosticsSnapshot GetSnapshot()
    {
        double avgMs = 0;
        double p95Ms = 0;
        if (_sampleCount > 0)
        {
            var valid = _frameSamples.Take(_sampleCount).OrderBy(x => x).ToArray();
            avgMs = valid.Average();
            p95Ms = valid[(int)Math.Floor((valid.Length - 1) * 0.95)];
        }
        double fps = avgMs > 0 ? Math.Min(240, 1000.0 / avgMs) : 0;

        var proc = Process.GetCurrentProcess();
        var now = DateTime.UtcNow;
        double wallMs = (now - _prevSampleUtc).TotalMilliseconds;
        double cpuMs = (proc.TotalProcessorTime - _prevCpuTime).TotalMilliseconds;
        _prevCpuTime = proc.TotalProcessorTime;
        _prevSampleUtc = now;

        double cpuPct = wallMs > 0
            ? Math.Clamp(cpuMs / (wallMs * Environment.ProcessorCount) * 100.0, 0.0, 100.0)
            : 0.0;

        return new PerformanceDiagnosticsSnapshot(
            CurrentFps: Math.Round(fps, 1),
            AverageFrameMs: Math.Round(avgMs, 2),
            P95FrameMs: Math.Round(p95Ms, 2),
            ProcessCpuPercent: Math.Round(cpuPct, 1),
            MemoryMb: Math.Round(proc.WorkingSet64 / (1024.0 * 1024.0), 1),
            Gen0Collections: GC.CollectionCount(0),
            Gen1Collections: GC.CollectionCount(1),
            Gen2Collections: GC.CollectionCount(2));
    }

    public void Dispose() => StopFrameTracking();
}
