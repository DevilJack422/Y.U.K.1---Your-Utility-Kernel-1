namespace YUK1.Services;

public interface ITrayIconService : IDisposable
{
    public void Initialize(Action onToggleWidget, Action<bool> onToggleAutoStart, bool isAutoStartEnable, Action onExit);
}
