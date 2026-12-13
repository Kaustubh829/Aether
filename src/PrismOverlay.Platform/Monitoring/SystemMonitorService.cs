using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace PrismOverlay.Platform.Monitoring;

public sealed record SystemMetricsSnapshot(
    double CpuPercent,
    double RamUsedGb,
    double RamTotalGb,
    double RamPercent,
    bool HasBattery,
    int BatteryPercent,
    bool IsCharging,
    double DownloadKBps,
    double UploadKBps,
    string ActiveNetworkName);

/// <summary>
/// Reads real Windows CPU (GetSystemTimes), RAM (GlobalMemoryStatusEx),
/// Battery (GetSystemPowerStatus), and Network throughput (NetworkInterface counters).
/// </summary>
public sealed class SystemMonitorService
{
    private ulong _prevIdle;
    private ulong _prevKernel;
    private ulong _prevUser;
    private bool _hasCpuBaseline;

    private long _prevBytesRx;
    private long _prevBytesTx;
    private DateTime _prevNetTime;
    private bool _hasNetBaseline;

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
        public ulong ToUInt64() => ((ulong)dwHighDateTime << 32) | dwLowDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

    public SystemMetricsSnapshot Sample()
    {
        double cpu = SampleCpu();
        var (usedGb, totalGb, ramPct) = SampleRam();
        var (hasBat, batPct, charging) = SampleBattery();
        var (downKBps, upKBps, netName) = SampleNetwork();

        return new SystemMetricsSnapshot(cpu, usedGb, totalGb, ramPct, hasBat, batPct, charging, downKBps, upKBps, netName);
    }

    private double SampleCpu()
    {
        if (!GetSystemTimes(out var idleFt, out var kernelFt, out var userFt)) return 0;
        ulong idle = idleFt.ToUInt64();
        ulong kernel = kernelFt.ToUInt64();
        ulong user = userFt.ToUInt64();

        if (!_hasCpuBaseline)
        {
            _prevIdle = idle;
            _prevKernel = kernel;
            _prevUser = user;
            _hasCpuBaseline = true;
            return 0;
        }

        ulong idleDiff = idle - _prevIdle;
        ulong kernelDiff = kernel - _prevKernel;
        ulong userDiff = user - _prevUser;
        ulong total = kernelDiff + userDiff;

        _prevIdle = idle;
        _prevKernel = kernel;
        _prevUser = user;

        if (total == 0) return 0;
        return Math.Clamp((total - idleDiff) * 100.0 / total, 0.0, 100.0);
    }

    private static (double UsedGb, double TotalGb, double Percent) SampleRam()
    {
        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (!GlobalMemoryStatusEx(ref mem) || mem.ullTotalPhys == 0)
        {
            return (0, 0, 0);
        }

        double totalGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
        double availGb = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
        double usedGb = totalGb - availGb;
        double pct = usedGb * 100.0 / totalGb;
        return (Math.Round(usedGb, 1), Math.Round(totalGb, 1), Math.Round(pct, 1));
    }

    private static (bool HasBattery, int Percent, bool IsCharging) SampleBattery()
    {
        if (!GetSystemPowerStatus(out var sps)) return (false, 0, false);
        bool noBattery = (sps.BatteryFlag & 128) != 0 || sps.BatteryLifePercent == 255;
        if (noBattery) return (false, 0, sps.ACLineStatus == 1);
        return (true, Math.Clamp((int)sps.BatteryLifePercent, 0, 100), sps.ACLineStatus == 1);
    }

    private (double DownKBps, double UpKBps, string Name) SampleNetwork()
    {
        long rx = 0;
        long tx = 0;
        string activeName = "Offline";

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up) continue;
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
            var stats = nic.GetIPStatistics();
            rx += stats.BytesReceived;
            tx += stats.BytesSent;
            if (activeName == "Offline") activeName = nic.Name;
        }

        var now = DateTime.UtcNow;
        if (!_hasNetBaseline)
        {
            _prevBytesRx = rx;
            _prevBytesTx = tx;
            _prevNetTime = now;
            _hasNetBaseline = true;
            return (0, 0, activeName);
        }

        double sec = (now - _prevNetTime).TotalSeconds;
        double down = sec > 0 ? Math.Max(0, (rx - _prevBytesRx) / 1024.0 / sec) : 0;
        double up = sec > 0 ? Math.Max(0, (tx - _prevBytesTx) / 1024.0 / sec) : 0;

        _prevBytesRx = rx;
        _prevBytesTx = tx;
        _prevNetTime = now;

        return (Math.Round(down, 1), Math.Round(up, 1), activeName);
    }
}
