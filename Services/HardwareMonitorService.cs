using System.Diagnostics;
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
        catch
        {
        }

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
        metric.StorgeUsedGb = usedGb;
        metric.StorgeTotalGb = totalGb;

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

    }

    private double ReadRamUsage()
    {

    }

    private (double UsedGb, double TotalGb) ReadStorageUsage()
    {

    }

    private double ReadGpuUsage()
    {

    }

    private void RefreshGpuCountersIfNeed()
    {

    }

    private (double UploadBps, double DownloadBps) ReadNetworkSpeed()
    {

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
                catch
                {
                }
            }
        }

        return (totalSent, totalReceived);
    }
}
