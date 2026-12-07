using YUK1.Models;

namespace YUK1.Services;

public interface IHardwareMonitorService : IDisposable
{
    public HardwareMetrics GetSnapshot();
    public void TrimBackgroundResources();
}
