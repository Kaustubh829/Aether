using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PrismOverlay.Platform.Audio;

public sealed record AudioSessionInfo(
    uint ProcessId,
    string AppName,
    int VolumePercent,
    bool IsMuted);

public sealed record AudioOutputDeviceInfo(
    string DeviceId,
    string FriendlyName,
    bool IsDefault);

/// <summary>
/// Enumerates and controls real per-application Windows audio sessions (IAudioSessionManager2)
/// and enumerates active Windows audio output devices (IMMDeviceEnumerator).
/// </summary>
public sealed class AudioSessionAndOutputService
{
    private const int eRender = 0;
    private const int eMultimedia = 1;
    private const int DEVICE_STATE_ACTIVE = 1;
    private const int CLSCTX_ALL = 23;
    private const int STGM_READ = 0;

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
    }

    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        int GetCount(out uint pcDevices);
        int Item(uint nDevice, out IMMDevice ppDevice);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int dwClsCtx, nint pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
    }

    [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        int GetCount(out uint cProps);
        int GetAt(uint iProp, out PROPERTYKEY pkey);
        int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct PROPVARIANT
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public nint pwszVal;
    }

    [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        int GetAudioSessionControl(nint AudioSessionGuid, uint StreamFlags, out nint SessionControl);
        int GetSimpleAudioVolume(nint AudioSessionGuid, uint StreamFlags, out nint AudioVolume);
        int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);
    }

    [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        int GetCount(out int SessionCount);
        int GetSession(int SessionIndex, out IAudioSessionControl Session);
    }

    [Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl
    {
        int GetState(out int pRetVal);
        int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
        int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
        int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
        int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
        int GetGroupingParam(out Guid pRetVal);
        int SetGroupingParam(ref Guid Override, ref Guid EventContext);
        int RegisterAudioSessionNotification(nint NewNotifications);
        int UnregisterAudioSessionNotification(nint NewNotifications);
    }

    [Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2 : IAudioSessionControl
    {
        new int GetState(out int pRetVal);
        new int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
        new int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
        new int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
        new int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
        new int GetGroupingParam(out Guid pRetVal);
        new int SetGroupingParam(ref Guid Override, ref Guid EventContext);
        new int RegisterAudioSessionNotification(nint NewNotifications);
        new int UnregisterAudioSessionNotification(nint NewNotifications);
        int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
        int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
        int GetProcessId(out uint pRetVal);
        int IsSystemSoundsSession();
        int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut);
    }

    [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISimpleAudioVolume
    {
        int SetMasterVolume(float fLevel, ref Guid EventContext);
        int GetMasterVolume(out float pfLevel);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid EventContext);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
    }

    private static readonly PROPERTYKEY PKEY_Device_FriendlyName = new()
    {
        fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
        pid = 14
    };

    public List<AudioSessionInfo> GetActiveSessions()
    {
        var result = new List<AudioSessionInfo>();
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            if (enumerator.GetDefaultAudioEndpoint(eRender, eMultimedia, out var device) != 0 || device is null)
                return result;

            Guid iidMgr = typeof(IAudioSessionManager2).GUID;
            device.Activate(ref iidMgr, CLSCTX_ALL, 0, out object mgrObj);
            if (mgrObj is not IAudioSessionManager2 mgr) return result;

            mgr.GetSessionEnumerator(out var sessionEnum);
            sessionEnum.GetCount(out int count);

            var seenPids = new HashSet<uint>();
            for (int i = 0; i < count; i++)
            {
                sessionEnum.GetSession(i, out var ctrl);
                if (ctrl is not IAudioSessionControl2 ctrl2) continue;

                ctrl2.GetState(out int state);
                if (state == 2) continue; // Expired

                ctrl2.GetProcessId(out uint pid);
                if (pid == 0 || !seenPids.Add(pid)) continue;

                string name = ResolveAppName(pid, ctrl2);
                if (ctrl is ISimpleAudioVolume vol)
                {
                    vol.GetMasterVolume(out float level);
                    vol.GetMute(out bool muted);
                    result.Add(new AudioSessionInfo(pid, name, (int)Math.Round(level * 100), muted));
                }
            }
        }
        catch
        {
            // Ignore transient COM enumeration errors
        }
        return result;
    }

    public bool SetSessionVolume(uint processId, int volumePercent)
    {
        return WithSessionVolume(processId, vol =>
        {
            Guid ctx = Guid.Empty;
            vol.SetMasterVolume((float)Math.Clamp(volumePercent / 100.0, 0.0, 1.0), ref ctx);
        });
    }

    public bool SetSessionMute(uint processId, bool muted)
    {
        return WithSessionVolume(processId, vol =>
        {
            Guid ctx = Guid.Empty;
            vol.SetMute(muted, ref ctx);
        });
    }

    public List<AudioOutputDeviceInfo> GetOutputDevices()
    {
        var list = new List<AudioOutputDeviceInfo>();
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            string? defaultId = null;
            if (enumerator.GetDefaultAudioEndpoint(eRender, eMultimedia, out var defDev) == 0 && defDev is not null)
            {
                defDev.GetId(out defaultId);
            }

            if (enumerator.EnumAudioEndpoints(eRender, DEVICE_STATE_ACTIVE, out var col) != 0 || col is null)
                return list;

            col.GetCount(out uint count);
            for (uint i = 0; i < count; i++)
            {
                col.Item(i, out var dev);
                dev.GetId(out string id);
                string friendly = id;
                if (dev.OpenPropertyStore(STGM_READ, out var props) == 0 && props is not null)
                {
                    var key = PKEY_Device_FriendlyName;
                    if (props.GetValue(ref key, out var pv) == 0 && pv.vt == 31 && pv.pwszVal != 0)
                    {
                        friendly = Marshal.PtrToStringUni(pv.pwszVal) ?? id;
                    }
                }
                list.Add(new AudioOutputDeviceInfo(id, friendly, id == defaultId));
            }
        }
        catch
        {
            // Ignore enumeration failure
        }
        return list;
    }

    private static bool WithSessionVolume(uint targetPid, Action<ISimpleAudioVolume> action)
    {
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            if (enumerator.GetDefaultAudioEndpoint(eRender, eMultimedia, out var device) != 0 || device is null)
                return false;

            Guid iidMgr = typeof(IAudioSessionManager2).GUID;
            device.Activate(ref iidMgr, CLSCTX_ALL, 0, out object mgrObj);
            if (mgrObj is not IAudioSessionManager2 mgr) return false;

            mgr.GetSessionEnumerator(out var sessionEnum);
            sessionEnum.GetCount(out int count);

            for (int i = 0; i < count; i++)
            {
                sessionEnum.GetSession(i, out var ctrl);
                if (ctrl is IAudioSessionControl2 ctrl2)
                {
                    ctrl2.GetProcessId(out uint pid);
                    if (pid == targetPid && ctrl is ISimpleAudioVolume vol)
                    {
                        action(vol);
                        return true;
                    }
                }
            }
        }
        catch
        {
            // Ignore COM error
        }
        return false;
    }

    private static string ResolveAppName(uint pid, IAudioSessionControl2 ctrl2)
    {
        try
        {
            using var proc = Process.GetProcessById((int)pid);
            if (!string.IsNullOrWhiteSpace(proc.ProcessName)) return proc.ProcessName;
        }
        catch
        {
            // Process may have exited or access denied
        }
        ctrl2.GetDisplayName(out string dn);
        return string.IsNullOrWhiteSpace(dn) ? $"PID {pid}" : dn;
    }
}
