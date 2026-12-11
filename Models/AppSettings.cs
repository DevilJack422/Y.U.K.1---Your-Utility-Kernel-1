using YUK1.Constants;

namespace YUK1.Models;

public class AppSettings
{
    public OllamaSettings Ollama { get; set; } = new();
    public HardwareMonitorSettings HardwareMonitor { get; set; } = new();
    public WidgetSettings Widget { get; set; } = new();
    public SecuritySettings Security { get; set; } = new();
    public List<string> ProtectedProcesses { get; set; } = new();
    public int GracefulCloseTimeoutMs { get; set; } = 2000;
}

public class OllamaSettings
{
    public string BaseUrl { get; set; } = AppConstants.Defaults.OllamaBaseUrl;
    public string ModelName { get; set; } = AppConstants.Defaults.OllamaModel;
    public string KeepAlive { get; set; } = AppConstants.Defaults.OllamaKeepAlive;
    public int TimeoutSeconds { get; set; } = AppConstants.Defaults.OllamaTimeoutSeconds; 
}

public class HardwareMonitorSettings
{
    public int PollIntervalMs { get; set; } = AppConstants.Defaults.HardwarePollIntervalMs;
    public int BackgroundPollIntervalMs { get; set; } = AppConstants.Defaults.HardwareBackgroundPollMs;
}

public class WidgetSettings
{
    public string Hotkey { get; set; } = AppConstants.Defaults.Hotkey;
    public string CurrentTheme { get; set; } = AppConstants.Defaults.ThemeName;
    public int PopoverAutoCloseSeconds { get; set; } = AppConstants.Defaults.PopoverAutoCloseSeconds;
    public bool AutoStartWithWindows { get; set; } = true;
}

public class SecuritySettings
{
    public List<string> AllowedTools { get; set; } = new();
    public bool RequireConfirmation { get; set; } = true;
    public Dictionary<string, string> AllowedApps { get; set; } = new(StringComparer.OrdinalIgnoreCase);
 }