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
    private readonly IAppLifecycleService _appLifecycle;
    private readonly IThemeService _themeService;
    private readonly Dictionary<string, Func<string?, string>> _toolHandlers;

    public CommandSecurityGuard(IConfigurationService configService, IHardwareMonitorService hardwareMonitor, IAppLifecycleService appLifecycle, IThemeService themeService)
    {
        _configService = configService;
        _hardwareMonitor = hardwareMonitor;
        _appLifecycle = appLifecycle;
        _themeService = themeService;
        _toolHandlers = new Dictionary<string, Func<string?, string>>(StringComparer.OrdinalIgnoreCase)
        {
            [AppConstants.Tools.GetSummary] = _ => BuildHardwareSummary(),
            [AppConstants.Tools.OpenApp] = arg => _appLifecycle.OpenApp(arg),
            [AppConstants.Tools.CloseApp] = arg => _appLifecycle.CloseApp(arg),
            [AppConstants.Tools.ChangeTheme] = arg => ExecuteChangeTheme(arg),
            [AppConstants.Tools.ToggleDarkMode] = _ => ToggleWindowsDarkMode()
        };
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
        if (StringComparer.OrdinalIgnoreCase.Equals(toolName, AppConstants.Tools.GetSummary) ||
            StringComparer.OrdinalIgnoreCase.Equals(toolName, AppConstants.Tools.ChangeTheme) ||
            StringComparer.OrdinalIgnoreCase.Equals(toolName, AppConstants.Tools.AddAllowedApp)) 
                return false;
        else return _configService.Settings.Security.RequireConfirmation;
    }

    public string BuildActionSummary(ToolCallRequest request)
    {
        if (request == null) return string.Empty;

        if (string.Equals(request.ToolName, AppConstants.Tools.OpenApp, StringComparison.OrdinalIgnoreCase))
            return $"Opene application: {request.Argument ?? "Not found!"}";
        else if (string.Equals(request.ToolName, AppConstants.Tools.CloseApp, StringComparison.OrdinalIgnoreCase))
            return $"Close application: {request.Argument}";
        else if (string.Equals(request.ToolName, AppConstants.Tools.ToggleDarkMode, StringComparison.OrdinalIgnoreCase))
            return "Switching Light / Dark theme of Windows 11.";

        return $"Excuting tool: {request.ToolName}!";
    }

    public string ExecuteSafeTool(ToolCallRequest request)
    {
        if (request == null) return string.Empty;

        if (!IsToolAllowed(request.ToolName))
            return "The command was blocked because it's not on the AllowedTools list!";

        return _toolHandlers.TryGetValue(request.ToolName, out var handler)
            ? handler(request.Argument) : $"{request.ToolName} is not supported";
    }

    private string BuildHardwareSummary()
    {
        var monitor = _hardwareMonitor.GetSnapshot();

        return $"CPU: {monitor.CpuUsagePercent:0}% | " +
                $"RAM: {monitor.RamUsagePercent:0}% | " +
                $"GPU: {monitor.GpuUsagePercent:0}% | " +
                $"Storge: {monitor.StorageUsedGb:0.0}/{monitor.StorageTotalGb:0} GB.";
    }

    private string ExecuteChangeTheme(string? themeName)
    {
        var availableThemes = _themeService.GetAvailableThemes();
        var list = string.Join(", ", availableThemes);

        if (string.IsNullOrWhiteSpace(themeName))
        {
            return $"Please specify a theme. Available themes: {list}";
        }

        var matchedTheme = availableThemes.FirstOrDefault(t => t.Equals(themeName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (matchedTheme == null)
            return $"Theme {themeName} not found. Available themes: {list}";


        bool success = _themeService.ApplyTheme(matchedTheme);
        if (success)
        {
            _configService.Settings.Widget.CurrentTheme = _themeService.CurrentTheme;
            _ = _configService.SaveAsync();
            return $"Switched theme to {_themeService.CurrentTheme}";
        }
        
        return $"Failed to apply theme {matchedTheme}";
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
