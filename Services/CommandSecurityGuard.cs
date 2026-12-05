using System.Diagnostics;
using Microsoft.Win32;
using YUK1.Constants;
using YUK1.Models;

namespace YUK1.Services;

public class CommandSecurityGuard : ICommandSecurityGuard
{
    private const string PersonalizeRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AppsLightThemeKey = "AppsUseLightTheme";
    private const string SystemLightThemKey = "SystemUsesLightTheme";

    private readonly IConfigurationService _configService;
    private readonly IHardwareMonitorService _hardwareMonitor;

    public CommandSecurityGuard(IConfigurationService configService, IHardwareMonitorService hardwareMonitor)
    {
        _configService = configService;
        _hardwareMonitor = hardwareMonitor;
    }

    public bool IsToolAllowed(string toolName)
    {
        if (string.IsNullOrWhiteSpace(toolName)) return false;

        foreach (var tool in _configService.Settings.Security.AllowedTools)
        {
            if (StringComparer.OrdinalIgnoreCase.Equals(tool, toolName.Trim()))
            {
                return true;
            }
        }

        return false;
    }

    public bool RequiresConfirmation(string toolName)
    {
        if (StringComparer.OrdinalIgnoreCase.Equals(toolName, AppConstants.Tools.GetSummary)) return false;
        else return _configService.Settings.Security.RequireConfirmation;
    }

    public string BuildActionSummary(ToolCallRequest request)
    {
        if (request == null) return string.Empty;

        if (string.Equals(request.ToolName, AppConstants.Tools.OpenApp, StringComparison.OrdinalIgnoreCase))
            return $"Excute open app: {request.Argument ?? "Not found!"}";
        else if (string.Equals(request.ToolName, AppConstants.Tools.ToggleDarkMode, StringComparison.OrdinalIgnoreCase))
            return "Switching Light / Dark theme of Windows 11.";

        return $"Excuting tool: {request.ToolName}!";
    }

    public string ExecuteSafeTool(ToolCallRequest request)
    {
        if (request == null) return string.Empty;

        if (!IsToolAllowed(request.ToolName)) return "The command was blocked because it's not on the AllowedTools list!";

        if (string.Equals(request.ToolName, AppConstants.Tools.GetSummary, StringComparison.OrdinalIgnoreCase))
        {
            BuildHardwareSummary();
            return "System monitor summary completed.";
        }
        else if (string.Equals(request.ToolName, AppConstants.Tools.OpenApp, StringComparison.OrdinalIgnoreCase))
        {
            OpenWhitelistedApp(request.Argument);
            return string.Empty;
        }
        else if (string.Equals(request.ToolName, AppConstants.Tools.ToggleDarkMode, StringComparison.OrdinalIgnoreCase))
        {
            ToggleWindowsDarkMode();
            return string.Empty;
        }

        return $"{request.Argument} is not supported!";
    }

    private string BuildHardwareSummary()
    {
        var monitor = _hardwareMonitor.GetSnapshot();

        return $"CPU: {monitor.CpuUsagePercent:0}% |" +
                $"RAM: {monitor.RamUsagePercent:0}% |" +
                $"GPU: {monitor.GpuUsagePercent:0}% |" +
                $"Storge: {monitor.StorageUsedGb:0.0}/{monitor.StorageTotalGb:0} GB.";
    }

    private string OpenWhitelistedApp(string? appName)
    {
        var allowedApps = _configService.Settings.Security.AllowedApps;

        if (string.IsNullOrWhiteSpace(appName) || !allowedApps.TryGetValue(appName.Trim(), out string? targetExe) || string.IsNullOrWhiteSpace(targetExe))
            return $"{appName} is not in the safe list to opened!";
        else
        {
            try { Process.Start(new ProcessStartInfo(targetExe) { UseShellExecute = true }); } catch {}
        }
        return $"Opened {appName}.";
    }

    private static string ToggleWindowsDarkMode()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizeRegistryPath, writable: true);
        if (key == null) return "Cannot access Registry!";

        int current = (key.GetValue(AppsLightThemeKey) as int?) ?? 0; // 0 is dark, 1 is light
        int nextValue = current == 0 ? 1 : 0;

        key.SetValue(AppsLightThemeKey, nextValue, RegistryValueKind.DWord);
        key.SetValue(SystemLightThemKey, nextValue, RegistryValueKind.DWord);

        if (nextValue == 0) return "Dark Mode switched.";
        else if (nextValue == 1) return "Light Mode switched.";

        return "Theme mode switched.";
    }
}
