using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;

namespace YUK1.Services;

public class TrayIconService : DisposableServiceBase, ITrayIconService
{
    private TaskbarIcon? _trayIcon;
    private Action? _onToggleWidget;

    public void Initialize(Action onToggleWidget, Action<bool> onToggleAutoStart, bool isAutoStartEnable, Action onExit)
    {
        _onToggleWidget = onToggleWidget;
        var menu = new ContextMenu();

        var toggleItem = new MenuItem { Header = "Show / Hide Y.U.K.1" };
        toggleItem.Click += (_, _) => onToggleWidget?.Invoke();

        var autoStartItem = new MenuItem
        {
            Header = "Startup with Windows",
            IsCheckable = true,
            IsChecked = isAutoStartEnable
        };
        autoStartItem.Click += (_, _) => onToggleAutoStart(autoStartItem.IsChecked);

        var separator = new Separator();

        var exitItem = new MenuItem { Header = "Exit Y.U.K.1" };
        exitItem.Click += (_, _) => onExit?.Invoke();

        menu.Items.Add(toggleItem);
        menu.Items.Add(autoStartItem);
        menu.Items.Add(separator);
        menu.Items.Add(exitItem);

        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "Y.U.K.1 - Alt+Space",
            Icon = SystemIcons.Application,
            ContextMenu = menu
        };
        _trayIcon.TrayLeftMouseDown += OnTrayLeftClick;
        _trayIcon.ForceCreate();
    }

    protected override void ReleaseResources()
    {
        if (_trayIcon != null)
        {
            _trayIcon.TrayLeftMouseDown -= OnTrayLeftClick;
            _trayIcon.Dispose();
            _trayIcon = null;
        }
    }

    private void OnTrayLeftClick(object sender, RoutedEventArgs e)
    {
        _onToggleWidget?.Invoke();
    }
}
