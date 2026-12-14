namespace YUK1.Services;

public interface IAppLifecycleService
{
    public event Action? AllowedAppsChanged;
    public string PickExecutableFile();
    public string OpenApp(string? alias);
    public string CloseApp(string? alias);
    public Task<(bool Success, string Message)> RegisterAppAsync(string? alias, string? exePath);
    public Task<bool> RemoveAppAsync(string alias);
}
