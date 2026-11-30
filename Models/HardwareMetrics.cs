namespace YUK1.Models;

public class HardwareMetrics
{
    public double CpuUsagePercent { get; set; }
    public double RamUsagePercent { get; set; }
    public double StorageUsedGb { get; set; }
    public double StorageTotalGb { get; set; }
    public double GpuUsagePercent { get; set; }
    public double NetUploadBytesPerSec { get; set; }
    public double NetDownloadBytesPerSec { get; set; }
}
