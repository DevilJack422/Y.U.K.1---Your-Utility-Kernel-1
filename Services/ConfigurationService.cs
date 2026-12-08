using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using YUK1.Constants;
using YUK1.Models;

namespace YUK1.Services;

public class ConfigurationService : IConfigurationService
{
    private const int MinOllamaTimeoutSeconds = 5;
    private const int MaxOllamaTimeoutSeconds = 120;
    private const int MinPollIntervalMs = 1000;
    private const int MaxPollIntervalMs = 5000;
    private const int MinBackgroundPollIntervalMs = 5000;
    private const int MinPopoverAutoCloseSeconds = 3;

    private readonly string _basePath;
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public AppSettings Settings { get; private set; } = new();

    public ConfigurationService(string? basePath = null)
    {
        _basePath = string.IsNullOrWhiteSpace(basePath) ? AppContext.BaseDirectory : basePath;

        Reload();
    }

    public void Reload()
    {
        var config = new ConfigurationBuilder().SetBasePath(_basePath).AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);

        var settings = new AppSettings();
        config.Build().Bind(settings);

        ValidateAndSanitize(settings);

        Settings = settings;
    }

    public async Task SaveAsync()
    {
        string filePath = Path.Combine(_basePath, "appsettings.json");
        var json = JsonSerializer.Serialize(Settings, WriteOptions);
        await File.WriteAllTextAsync(filePath, json); 
    }

    private static void ValidateAndSanitize(AppSettings settings)
    {
        settings.Ollama ??= new OllamaSettings();
        settings.HardwareMonitor ??= new HardwareMonitorSettings();
        settings.Widget ??= new WidgetSettings();
        settings.Security ??= new SecuritySettings();

        if (!Uri.TryCreate(settings.Ollama.BaseUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            settings.Ollama.BaseUrl = AppConstants.Defaults.OllamaBaseUrl;
        }
        settings.Ollama.TimeoutSeconds = Math.Clamp(settings.Ollama.TimeoutSeconds, MinOllamaTimeoutSeconds, MaxOllamaTimeoutSeconds);

        settings.HardwareMonitor.PollIntervalMs = Math.Clamp(settings.HardwareMonitor.PollIntervalMs, MinPollIntervalMs, MaxPollIntervalMs);
        if (settings.HardwareMonitor.BackgroundPollIntervalMs < 0)
        {
            settings.HardwareMonitor.BackgroundPollIntervalMs = 0;
        }
        else if (settings.HardwareMonitor.BackgroundPollIntervalMs > 0 && settings.HardwareMonitor.BackgroundPollIntervalMs < MinBackgroundPollIntervalMs)
        {
            settings.HardwareMonitor.BackgroundPollIntervalMs = MinBackgroundPollIntervalMs;
        }

        settings.Widget.PopoverAutoCloseSeconds = Math.Max(MinPopoverAutoCloseSeconds, settings.Widget.PopoverAutoCloseSeconds);

        settings.Security.AllowedTools = (settings.Security.AllowedTools ?? new List<string>()).Where(tool => !string.IsNullOrWhiteSpace(tool))
                                                                                                .Select(tool => tool.Trim())
                                                                                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                                                                                .ToList();
        settings.Security.AllowedApps = (settings.Security.AllowedApps ?? new Dictionary<string, string>()).Where(app => !string.IsNullOrWhiteSpace(app.Key) && !string.IsNullOrWhiteSpace(app.Value))
                                                                                                            .ToDictionary(app => app.Key.Trim(), app => app.Value.Trim(), StringComparer.OrdinalIgnoreCase);
    }
}
