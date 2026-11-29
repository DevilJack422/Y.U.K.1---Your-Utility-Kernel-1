using Microsoft.Win32;

namespace YUK1.Services;

public class StartupService : IStartupService
{
    private const string RunRegisterPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "YUK1";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunRegisterPath, writable: false);
        if (key == null) return false;

        string? exePath = key.GetValue(AppName) as string;

        return !string.IsNullOrWhiteSpace(exePath);
    }

    public void SetEnabled(bool enable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunRegisterPath, writable: true);
        if (key == null) return;

        if (enable)
        {
            var exePath = Environment.ProcessPath;
            if (exePath != null)
            {
                key.SetValue(AppName, $"\"{exePath}\"");
            }
        }
        else
        {
            key.DeleteValue(AppName, throwOnMissingValue: false);
        }
    }
}
