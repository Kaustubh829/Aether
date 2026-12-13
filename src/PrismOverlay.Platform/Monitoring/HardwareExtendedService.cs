using System.IO;
using System.Management;

namespace PrismOverlay.Platform.Monitoring;

public sealed record DriveStorageInfo(
    string Name,
    string Label,
    string DriveType,
    double UsedGb,
    double TotalGb,
    double FreeGb,
    double UsedPercent);

public sealed record ThermalAndGpuInfo(
    string GpuName,
    double? GpuVramGb,
    double? CpuTempCelsius,
    string TempStatus);

/// <summary>
/// Provides real hardware brightness (WMI), storage drive capacities (DriveInfo),
/// GPU adapter info, and thermal sensor readings where exposed by firmware.
/// </summary>
public sealed class HardwareExtendedService
{
    public (int BrightnessPercent, bool Supported) GetBrightness()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness");
            foreach (ManagementObject obj in searcher.Get())
            {
                if (obj["CurrentBrightness"] is byte b)
                {
                    return (b, true);
                }
            }
        }
        catch
        {
            // External desktop monitors without WMI brightness return unsupported
        }
        return (100, false);
    }

    public bool SetBrightness(int percent)
    {
        try
        {
            byte level = (byte)Math.Clamp(percent, 0, 100);
            using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessMethods");
            foreach (ManagementObject obj in searcher.Get())
            {
                obj.InvokeMethod("WmiSetBrightness", [1u, level]);
                return true;
            }
        }
        catch
        {
            // Unsupported hardware
        }
        return false;
    }

    public List<DriveStorageInfo> GetStorageDrives()
    {
        var list = new List<DriveStorageInfo>();
        foreach (var d in DriveInfo.GetDrives())
        {
            if (!d.IsReady) continue;
            if (d.DriveType is not (DriveType.Fixed or DriveType.Removable)) continue;

            double totalGb = d.TotalSize / (1024.0 * 1024.0 * 1024.0);
            double freeGb = d.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            double usedGb = Math.Max(0, totalGb - freeGb);
            double pct = totalGb > 0 ? usedGb * 100.0 / totalGb : 0;

            list.Add(new DriveStorageInfo(
                d.Name.TrimEnd('\\'),
                string.IsNullOrWhiteSpace(d.VolumeLabel) ? "Local Disk" : d.VolumeLabel,
                d.DriveType.ToString(),
                Math.Round(usedGb, 1),
                Math.Round(totalGb, 1),
                Math.Round(freeGb, 1),
                Math.Round(pct, 1)));
        }
        return list;
    }

    public ThermalAndGpuInfo GetGpuAndThermalInfo()
    {
        string gpuName = "Unavailable";
        double? vramGb = null;
        try
        {
            using var gpuSearch = new ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController");
            foreach (ManagementObject obj in gpuSearch.Get())
            {
                gpuName = obj["Name"]?.ToString() ?? "Unknown GPU";
                if (obj["AdapterRAM"] is uint ram && ram > 0)
                {
                    vramGb = Math.Round(ram / (1024.0 * 1024.0 * 1024.0), 1);
                }
                break;
            }
        }
        catch
        {
            // Ignore WMI failure
        }

        double? cpuTemp = null;
        string tempStatus = "Unavailable (blocked by ACPI/firmware)";
        try
        {
            using var tempSearch = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
            foreach (ManagementObject obj in tempSearch.Get())
            {
                if (obj["CurrentTemperature"] is uint raw && raw > 2732)
                {
                    cpuTemp = Math.Round((raw / 10.0) - 273.15, 1);
                    tempStatus = "Active (ACPI Thermal Zone)";
                    break;
                }
            }
        }
        catch
        {
            // Requires admin or unsupported ACPI thermal zone on many laptops
        }

        return new ThermalAndGpuInfo(gpuName, vramGb, cpuTemp, tempStatus);
    }
}
