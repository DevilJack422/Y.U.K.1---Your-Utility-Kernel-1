using Microsoft.Win32;
using YUK1.Constants;

namespace YUK1.Services;

public class StartupService : IStartupService
{
    private const string RunRegisterPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunRegisterPath, writable: false);
        if (key == null) return false;

        string? exePath = key.GetValue(AppConstants.AppName) as string;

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
                key.SetValue(AppConstants.AppName, $"\"{exePath}\"");
            }
        }
        else
        {
            key.DeleteValue(AppConstants.AppName, throwOnMissingValue: false);
        }
    }
}
