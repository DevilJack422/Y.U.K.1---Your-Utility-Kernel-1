using System.Diagnostics;
using System.IO;
using Microsoft.Win32;


namespace YUK1.Services;

public class AppLifecycleService : IAppLifecycleService
{
    private static readonly HashSet<string> HardProtectedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "yuk1", "explorer", "svchost",
        "csrss", "winlogon", "lsass",
        "dwm", "system", "ollama"
    };

    private readonly IConfigurationService _configService;

    public event Action? AllowedAppsChanged;

    public AppLifecycleService(IConfigurationService configService)
    {
        _configService = configService;
    }

    public string PickExecutableFile()
    {
        var dialog = new OpenFileDialog { Filter = "Application (*.exe)|*.exe", Title = "Select an application for Y.U.K.1" };
        if (dialog.ShowDialog() == true)
        {
            return dialog.FileName;
        }

        return string.Empty;
    }

    public string OpenApp(string? alias)
    {
        var allowedApps = _configService.Settings.Security.AllowedApps;

        if (string.IsNullOrWhiteSpace(alias) || !allowedApps.TryGetValue(alias.Trim(), out string? targetExe) || string.IsNullOrWhiteSpace(targetExe))
            return $"{alias} is not in the safe list to opened!";
        else
        {
            try { Process.Start(new ProcessStartInfo(targetExe) { UseShellExecute = true }); }
            catch { return $"Failed to open {alias}."; }
        }
        return $"Opened {alias}.";
    }

    public string CloseApp(string? alias)
    {
        var allowedApps = _configService.Settings.Security.AllowedApps;
        int closedCount = 0;

        if (string.IsNullOrWhiteSpace(alias) || !allowedApps.TryGetValue(alias.Trim(), out string? targetExe) || string.IsNullOrWhiteSpace(targetExe))
            return $"{alias} is not in the safe list to close!";

        string procName = Path.GetFileNameWithoutExtension(targetExe);
        if (HardProtectedNames.Contains(procName) || _configService.Settings.Security.ProtectedProcesses.Contains(procName, StringComparer.OrdinalIgnoreCase))
            return $"{procName} is a protected system process!";

        var procs = Process.GetProcessesByName(procName);
        if (procs.Length == 0) return $"{alias} is not currently running.";

        foreach (var proc in procs)
        {
            using (proc)
            {
                if (proc.Id == Environment.ProcessId) continue;
                try
                {
                    if (!proc.HasExited) proc.Kill();
                    proc.CloseMainWindow();
                    proc.WaitForExit(_configService.Settings.Security.GracefulCloseTimeoutMs);
                    closedCount++;
                }
                catch { }
            }
        }

        return $"Closed {alias} ({closedCount} process(es)).";
    }

    public async Task<(bool Success, string Message)> RegisterAppAsync(string? alias, string? exePath)
    {
        var cleanPath = exePath?.Trim().Trim('"') ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanPath)) return (false, "Executable path cannot be empty!");

        bool hasDirectorySeparator = cleanPath.Contains('/') || cleanPath.Contains('\\');
        if (hasDirectorySeparator && !File.Exists(cleanPath)) return (false, "Executable file path does not exist!");

        if (string.IsNullOrWhiteSpace(alias)) alias = Path.GetFileNameWithoutExtension(cleanPath);

        alias = alias.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(alias)) return (false, "Invaild app alias!");

        _configService.Settings.Security.AllowedApps[alias] = cleanPath;
        await _configService.SaveAsync();
        AllowedAppsChanged?.Invoke();

        return (true, $"Added {alias} successfully! You can now ask me to open or close {alias}");
    }

    public async Task<bool> RemoveAppAsync(string alias)
    {
        if (string.IsNullOrWhiteSpace(alias)) return false;

        if (_configService.Settings.Security.AllowedApps.Remove(alias.Trim()))
        {
            await _configService.SaveAsync();
            AllowedAppsChanged?.Invoke();
            return true;
        }
        else return false;
    }
}
