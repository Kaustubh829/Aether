using System.Runtime.InteropServices;

namespace PrismOverlay.Platform.Audio;

/// <summary>
/// Real Windows Core Audio (WASAPI / IAudioEndpointVolume) integration for reading and setting
/// the actual system master volume and mute state.
/// </summary>
public sealed class CoreAudioService
{
    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int dwStateMask, out nint ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int dwClsCtx, nint pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(nint pNotify);
        int UnregisterControlChangeNotify(nint pNotify);
        int GetChannelCount(out uint pnChannelCount);
        int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
        int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
        int GetMasterVolumeLevel(out float pfLevelDB);
        int GetMasterVolumeLevelScalar(out float pfLevel);
        int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
        int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
        int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
        int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
    }

    private const int eRender = 0;
    private const int eMultimedia = 1;
    private const int CLSCTX_ALL = 23;

    public (int VolumePercent, bool IsMuted, bool Available) GetMasterVolume()
    {
        try
        {
            var vol = GetEndpointVolume();
            if (vol is null) return (0, false, false);
            vol.GetMasterVolumeLevelScalar(out float scalar);
            vol.GetMute(out bool muted);
            return ((int)Math.Round(scalar * 100), muted, true);
        }
        catch
        {
            return (0, false, false);
        }
    }

    public bool SetMasterVolume(int percent)
    {
        try
        {
            var vol = GetEndpointVolume();
            if (vol is null) return false;
            float scalar = (float)Math.Clamp(percent / 100.0, 0.0, 1.0);
            Guid ctx = Guid.Empty;
            vol.SetMasterVolumeLevelScalar(scalar, ref ctx);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool SetMuted(bool muted)
    {
        try
        {
            var vol = GetEndpointVolume();
            if (vol is null) return false;
            Guid ctx = Guid.Empty;
            vol.SetMute(muted, ref ctx);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static IAudioEndpointVolume? GetEndpointVolume()
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        int hr = enumerator.GetDefaultAudioEndpoint(eRender, eMultimedia, out var device);
        if (hr != 0 || device is null) return null;

        Guid iid = typeof(IAudioEndpointVolume).GUID;
        device.Activate(ref iid, CLSCTX_ALL, 0, out object obj);
        return obj as IAudioEndpointVolume;
    }
}
