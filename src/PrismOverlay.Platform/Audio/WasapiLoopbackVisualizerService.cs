using System.Numerics;
using System.Runtime.InteropServices;

namespace PrismOverlay.Platform.Audio;

/// <summary>
/// Genuine real-time system audio visualizer using WASAPI Loopback capture
/// (IAudioClient + AUDCLNT_STREAMFLAGS_LOOPBACK) and a Cooley-Tukey FFT.
/// Does not use microphone input and does not record/store audio.
/// </summary>
public sealed class WasapiLoopbackVisualizerService : IDisposable
{
    private const int eRender = 0;
    private const int eConsole = 0;
    private const int CLSCTX_ALL = 23;
    private const int AUDCLNT_SHAREMODE_SHARED = 0;
    private const uint AUDCLNT_STREAMFLAGS_LOOPBACK = 0x00020000;
    private const int FftSize = 512;
    private const int BandCount = 24;

    private Thread? _captureThread;
    private volatile bool _running;
    private readonly double[] _bands = new double[BandCount];
    private readonly object _bandLock = new();

    public bool IsCapturing => _running;
    public string Status { get; private set; } = "Idle";

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int dwStateMask, out nint ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int dwClsCtx, nint pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    }

    [Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioClient
    {
        int Initialize(int ShareMode, uint StreamFlags, long hnsBufferDuration, long hnsPeriodicity, nint pFormat, nint AudioSessionGuid);
        int GetBufferSize(out uint pNumBufferFrames);
        int GetStreamLatency(out long phnsLatency);
        int GetCurrentPadding(out uint pNumPaddingFrames);
        int IsFormatSupported(int ShareMode, nint pFormat, out nint ppClosestMatch);
        int GetMixFormat(out nint ppDeviceFormat);
        int GetDevicePeriod(out long phnsDefaultDevicePeriod, out long phnsMinimumDevicePeriod);
        int Start();
        int Stop();
        int Reset();
        int SetEventHandle(nint eventHandle);
        int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
    }

    [Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioCaptureClient
    {
        int GetBuffer(out nint ppData, out uint pNumFramesToRead, out uint pdwFlags, out ulong pu64DevicePosition, out ulong pu64QPCPosition);
        int ReleaseBuffer(uint NumFramesRead);
        int GetNextPacketSize(out uint pNumFramesInNextPacket);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WAVEFORMATEX
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public uint nSamplesPerSec;
        public uint nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    public void Start()
    {
        if (_running) return;
        _running = true;
        _captureThread = new Thread(CaptureLoop)
        {
            IsBackground = true,
            Name = "PrismOverlay-WASAPI-Loopback"
        };
        _captureThread.SetApartmentState(ApartmentState.MTA);
        _captureThread.Start();
    }

    public void Stop()
    {
        _running = false;
        lock (_bandLock)
        {
            Array.Clear(_bands, 0, _bands.Length);
        }
        Status = "Paused";
    }

    public double[] GetSpectrumSnapshot(double sensitivity = 1.0)
    {
        var copy = new double[BandCount];
        lock (_bandLock)
        {
            for (int i = 0; i < BandCount; i++)
            {
                copy[i] = Math.Clamp(_bands[i] * sensitivity, 0.0, 1.0);
            }
        }
        return copy;
    }

    private void CaptureLoop()
    {
        IAudioClient? client = null;
        nint mixFormatPtr = 0;
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            if (enumerator.GetDefaultAudioEndpoint(eRender, eConsole, out var device) != 0 || device is null)
            {
                Status = "No default audio output";
                _running = false;
                return;
            }

            Guid iidClient = typeof(IAudioClient).GUID;
            device.Activate(ref iidClient, CLSCTX_ALL, 0, out object clientObj);
            client = clientObj as IAudioClient;
            if (client is null)
            {
                Status = "IAudioClient unavailable";
                _running = false;
                return;
            }

            client.GetMixFormat(out mixFormatPtr);
            var wfx = Marshal.PtrToStructure<WAVEFORMATEX>(mixFormatPtr);
            int hr = client.Initialize(AUDCLNT_SHAREMODE_SHARED, AUDCLNT_STREAMFLAGS_LOOPBACK, 10_000_000 / 5, 0, mixFormatPtr, 0);
            if (hr != 0)
            {
                Status = $"Loopback init failed (0x{hr:X8})";
                _running = false;
                return;
            }

            Guid iidCap = typeof(IAudioCaptureClient).GUID;
            client.GetService(ref iidCap, out object capObj);
            if (capObj is not IAudioCaptureClient capture)
            {
                _running = false;
                return;
            }

            client.Start();
            Status = "Active (WASAPI Loopback)";

            var sampleRing = new float[FftSize];
            int ringIdx = 0;
            var fftBuf = new Complex[FftSize];

            while (_running)
            {
                Thread.Sleep(20);
                while (capture.GetNextPacketSize(out uint packetFrames) == 0 && packetFrames > 0)
                {
                    if (capture.GetBuffer(out nint dataPtr, out uint frames, out uint flags, out _, out _) != 0)
                        break;

                    bool silent = (flags & 0x2) != 0;
                    int channels = Math.Max(1, (int)wfx.nChannels);
                    int bytesPerSample = Math.Max(2, wfx.wBitsPerSample / 8);

                    if (!silent && dataPtr != 0 && bytesPerSample == 4)
                    {
                        unsafe
                        {
                            float* fPtr = (float*)dataPtr;
                            for (int f = 0; f < frames; f++)
                            {
                                float mono = 0;
                                for (int c = 0; c < channels; c++) mono += fPtr[f * channels + c];
                                sampleRing[ringIdx] = mono / channels;
                                ringIdx = (ringIdx + 1) % FftSize;
                            }
                        }
                    }
                    else
                    {
                        for (int f = 0; f < frames; f++)
                        {
                            sampleRing[ringIdx] = 0;
                            ringIdx = (ringIdx + 1) % FftSize;
                        }
                    }

                    capture.ReleaseBuffer(frames);
                }

                // Compute Hann-windowed FFT
                for (int i = 0; i < FftSize; i++)
                {
                    int idx = (ringIdx + i) % FftSize;
                    double window = 0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (FftSize - 1)));
                    fftBuf[i] = new Complex(sampleRing[idx] * window, 0);
                }
                FftInPlace(fftBuf);

                lock (_bandLock)
                {
                    int usableBins = FftSize / 4; // focus on musical frequencies
                    int binsPerBand = Math.Max(1, usableBins / BandCount);
                    for (int b = 0; b < BandCount; b++)
                    {
                        double sum = 0;
                        for (int k = 0; k < binsPerBand; k++)
                        {
                            int bin = 1 + b * binsPerBand + k;
                            sum += fftBuf[bin].Magnitude;
                        }
                        double raw = Math.Clamp((sum / binsPerBand) * 0.18, 0.0, 1.0);
                        // Smooth decay when audio stops
                        _bands[b] = raw > _bands[b] ? raw : (_bands[b] * 0.72 + raw * 0.28);
                    }
                }
            }

            client.Stop();
        }
        catch (Exception ex)
        {
            Status = $"Unavailable ({ex.Message})";
        }
        finally
        {
            if (mixFormatPtr != 0) Marshal.FreeCoTaskMem(mixFormatPtr);
            _running = false;
        }
    }

    private static void FftInPlace(Complex[] buffer)
    {
        int n = buffer.Length;
        int j = 0;
        for (int i = 1; i < n; i++)
        {
            int bit = n >> 1;
            while ((j & bit) != 0)
            {
                j ^= bit;
                bit >>= 1;
            }
            j ^= bit;
            if (i < j) (buffer[i], buffer[j]) = (buffer[j], buffer[i]);
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2.0 * Math.PI / len;
            Complex wlen = new(Math.Cos(ang), Math.Sin(ang));
            for (int i = 0; i < n; i += len)
            {
                Complex w = Complex.One;
                for (int k = 0; k < len / 2; k++)
                {
                    Complex u = buffer[i + k];
                    Complex v = buffer[i + k + len / 2] * w;
                    buffer[i + k] = u + v;
                    buffer[i + k + len / 2] = u - v;
                    w *= wlen;
                }
            }
        }
    }

    public void Dispose() => Stop();
}
