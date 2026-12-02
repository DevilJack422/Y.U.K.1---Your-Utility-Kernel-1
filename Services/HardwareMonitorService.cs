using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using Hardware.Info;
using YUK1.Models;

namespace YUK1.Services;

public class HardwareMonitorService : IHardwareMonitorService
{
    private readonly HardwareInfo _hardwareInfo = new HardwareInfo();
    private readonly Stopwatch _netStopwatch = new();

    private PerformanceCounter? _cpuCounter;
    private List<PerformanceCounter> _gpuCounters = new();
    private DateTime _lastGpuRefreshTime;
    private long _lastBytesSent, _lastBytesReceived;

    public HardwareMonitorService()
    {
        try
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _cpuCounter.NextValue();
        }
        catch { }

        RefreshGpuCountersIfNeed();
        (_lastBytesSent, _lastBytesReceived) = ReadTotalNetworkBytes();
        _netStopwatch.Start();

    }

    public HardwareMetrics GetSnapshot()
    {
        var metric = new HardwareMetrics();

        var usedCpu = ReadCpuUsage();
        metric.CpuUsagePercent = usedCpu;

        var usedRam = ReadRamUsage();
        metric.RamUsagePercent = usedRam;

        var (usedGb, totalGb) = ReadStorageUsage();
        metric.StorageUsedGb = usedGb;
        metric.StorageTotalGb = totalGb;

        var usedGpu = ReadGpuUsage();
        metric.GpuUsagePercent = usedGpu;

        var (uploadBps, downloadBps) = ReadNetworkSpeed();
        metric.NetUploadBytesPerSec = uploadBps;
        metric.NetDownloadBytesPerSec = downloadBps;

        return metric;
    }

    public void Dispose()
    {
        _cpuCounter?.Dispose();
        foreach (var gpu in _gpuCounters)
        {
            gpu?.Dispose();
        }
        _gpuCounters.Clear();

    }

    private double ReadCpuUsage()
    {
        if (_cpuCounter == null) return 0f;

        try
        {
            double cpuNextValue = _cpuCounter.NextValue();
            cpuNextValue = Math.Clamp(cpuNextValue, 0, 100);
            return cpuNextValue;
        }
        catch
        {
            return 0;
        }

        
    }

    private double ReadRamUsage()
    {
        _hardwareInfo.RefreshMemoryStatus();

        var total = _hardwareInfo.MemoryStatus.TotalPhysical;
        var available = _hardwareInfo.MemoryStatus.AvailablePhysical;
        if (total == 0) return 0f;

        double ramUsed = (total - available) * 100.0 / total;
        ramUsed = Math.Clamp(ramUsed, 0, 100);

        return ramUsed;
    }

    private (double UsedGb, double TotalGb) ReadStorageUsage()
    {
        double totalBytes = 0f;
        double freeBytes = 0f;

        foreach (var drive in DriveInfo.GetDrives())
        {
            if (drive.IsReady && drive.DriveType == DriveType.Fixed)
            {
                totalBytes += drive.TotalSize;
                freeBytes += drive.TotalFreeSpace;
            }
        }

        const double bytesPerGb = 1024.0 * 1024.0 * 1024.0;
        double totalGb = totalBytes / bytesPerGb;
        double freeGb = freeBytes / bytesPerGb;
        double usedGb = totalGb - freeGb;

        return (usedGb, totalGb);
    }

    private double ReadGpuUsage()
    {
        RefreshGpuCountersIfNeed();

        double totalGpu = 0;
        foreach (var counter in _gpuCounters)
        {
            try { totalGpu += counter.NextValue(); }
            catch { }
        }

        totalGpu = Math.Clamp(totalGpu, 0, 100);
        return totalGpu;
    }

    private void RefreshGpuCountersIfNeed()
    {
        if ((DateTime.UtcNow - _lastGpuRefreshTime).TotalSeconds < 10) return;
        _lastGpuRefreshTime = DateTime.UtcNow;

        foreach (var counter in _gpuCounters) { counter.Dispose(); }
        _gpuCounters.Clear();

        try
        {
            if (PerformanceCounterCategory.Exists("GPU Engine"))
            {
                var category = new PerformanceCounterCategory("GPU Engine");
                foreach (string name in category.GetInstanceNames())
                {
                    if (name.Contains("engtype_3D", StringComparison.OrdinalIgnoreCase))
                    {
                        var counter = new PerformanceCounter("GPU Engine", "Utilization Percentage", name);
                        counter.NextValue();
                        _gpuCounters.Add(counter);
                    }
                }
            }
        }
        catch { }
    }

    private (double UploadBps, double DownloadBps) ReadNetworkSpeed()
    {
        double elapsedSeconds = _netStopwatch.Elapsed.TotalSeconds;
        _netStopwatch.Restart();

        var (currentSent, currentReceived) = ReadTotalNetworkBytes();

        double uploadBps = 0;
        double downloadBps = 0;

        if (elapsedSeconds > 0.05 && currentSent >= _lastBytesSent && currentReceived >= _lastBytesReceived)
        {
            uploadBps = (currentSent - _lastBytesSent) / elapsedSeconds;
            downloadBps = (currentReceived - _lastBytesReceived) / elapsedSeconds;
        }

        _lastBytesSent = currentSent;
        _lastBytesReceived = currentReceived;

        return (uploadBps, downloadBps);
    }

    private static (long BytesSent, long BytesReceived) ReadTotalNetworkBytes()
    {
        long totalSent = 0;
        long totalReceived = 0;

        foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (networkInterface.OperationalStatus == OperationalStatus.Up
                && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback
                && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            {
                try
                {
                    var stats = networkInterface.GetIPStatistics();
                    totalSent += stats.BytesSent;
                    totalReceived += stats.BytesReceived;
                }
                catch { }
            }
        }

        return (totalSent, totalReceived);
    }
}
