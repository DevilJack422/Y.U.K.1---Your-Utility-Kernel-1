using System.Configuration;
using System.Data;
using System.Windows;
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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _configService = new ConfigurationService();
        var setting = _configService.Settings;

        _startupService = new StartupService();
        _startupService.SetEnabled(setting.Widget.AutoStartWithWindows);

        _mainWindow = new MainWindow();
        _mainWindow.Show();

        _hotkeyService = new HotkeyService();
        _hotkeyService.Register(setting.Widget.Hotkey, _mainWindow.ToggleVisibility);

        _trayIconService = new TrayIconService();
        _trayIconService.Initialize(_mainWindow.ToggleVisibility, _startupService.SetEnabled, _startupService.IsEnabled(), ExitApplication);

        _hardwareMonitorService = new HardwareMonitorService();
        _mainWindow.AttachHardwareMonitor(_hardwareMonitorService, setting.HardwareMonitor.PollIntervalMs);

        var chatHistory = new ChatHistoryService();
        _mainWindow.AttachChatService(chatHistory, setting.Widget.PopoverAutoCloseSeconds);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _trayIconService?.Dispose();
        _hardwareMonitorService?.Dispose();
        base.OnExit(e);
    }

    private void ExitApplication()
    {
        _mainWindow?.PrepareForShutdown();
        Shutdown();
    }
}

