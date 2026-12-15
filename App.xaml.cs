using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using YUK1.Services;

namespace YUK1;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private IConfigurationService? _configService;
    private IStartupService? _startupService;
    private IHotkeyService? _hotkeyService;
    private ITrayIconService? _trayIconService;
    private IHardwareMonitorService? _hardwareMonitorService;
    private MainWindow? _mainWindow;
    private IOllamaClient? _ollamaClient;
    private ICommandSecurityGuard? _securityGuard;
    private IThemeService? _themeService;
    private IAppLifecycleService? _appLifecycle;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

        _configService = new ConfigurationService();
        var setting = _configService.Settings;

        _startupService = new StartupService();
        _startupService.SetEnabled(setting.Widget.AutoStartWithWindows);
        
        _themeService = new ThemeService();
        _themeService.ApplyTheme(setting.Widget.CurrentTheme);
        
        _appLifecycle = new AppLifecycleService(_configService);

        _mainWindow = new MainWindow();
        _mainWindow.AttachSettingService(_configService, _themeService, _appLifecycle);
        _mainWindow.Show();

        _hotkeyService = new HotkeyService();
        _hotkeyService.Register(setting.Widget.Hotkey, _mainWindow.ToggleVisibility);

        _trayIconService = new TrayIconService();
        _trayIconService.Initialize(_mainWindow.ToggleVisibility, _startupService.SetEnabled, _startupService.IsEnabled(), ExitApplication);

        _hardwareMonitorService = new HardwareMonitorService();
        _mainWindow.AttachHardwareMonitor(_hardwareMonitorService, setting.HardwareMonitor.PollIntervalMs);

        _ollamaClient = new OllamaClient(_configService, _themeService);
        _securityGuard = new CommandSecurityGuard(_configService, _hardwareMonitorService, _appLifecycle, _themeService);

        var chatHistory = new ChatHistoryService();
        _mainWindow.AttachChatService(chatHistory, setting.Widget.PopoverAutoCloseSeconds, _ollamaClient, _securityGuard);
        _ = _mainWindow.CheckAiConnectionOnStartupAsync();

    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _trayIconService?.Dispose();
        _hardwareMonitorService?.Dispose();
        _ollamaClient?.Dispose();
        base.OnExit(e);
    }

    private void ExitApplication()
    {
        _mainWindow?.PrepareForShutdown();
        Shutdown();
    }
}

