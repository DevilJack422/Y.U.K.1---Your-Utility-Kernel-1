namespace YUK1.Services;

public interface IStartupService
{
    public bool IsEnabled();
    public void SetEnabled(bool enable);
}
