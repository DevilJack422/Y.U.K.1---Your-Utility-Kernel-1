using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using YUK1.Constants;
using YUK1.Services;

namespace YUK1;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private IHardwareMonitorService? _hardwareMonitor;
    private DispatcherTimer? _hardwareTimer;

    private bool _isPollingHardware;
    private bool _allowedClose;

    public MainWindow()
    {
        InitializeComponent();
    }

    public void PrepareForShutdown()
    {
        _allowedClose = true;
    }

    public void ToggleVisibility()
    {
        if (!IsVisible)
        {
            Show();
            Activate();
            ChatInputBox.Focus();
            return;
        }
        Hide();
    }

    public void AttachHardwareMonitor(IHardwareMonitorService monitor, int pollIntervalMs)
    {
        _hardwareMonitor = monitor;

        _hardwareTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(pollIntervalMs) };

        IsVisibleChanged += OnWindowVisibilityChanged;

        _hardwareTimer.Tick += OnHardwareTimerTick;
        if (IsVisible) _hardwareTimer.Start();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowedClose)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    private void WidgetRoot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void OnWindowVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible) _hardwareTimer?.Start();
        else _hardwareTimer?.Stop();
    }

    private async void OnHardwareTimerTick(object? sender, EventArgs e)
    {
        if (_hardwareMonitor == null || _isPollingHardware) return;
        _isPollingHardware = true;

        try
        {
            var metrics = await Task.Run(() => _hardwareMonitor.GetSnapshot());

            CpuValueText.Text = $"{metrics.CpuUsagePercent:0}%";
            RamValueText.Text = $"{metrics.RamUsagePercent:0}%";
            MemoryValueText.Text = $"{metrics.StorageUsedGb:0.0} GB";
            GpuValueText.Text = $"{metrics.GpuUsagePercent:0}%";
            NetUpValueText.Text = FormatSpeed(metrics.NetUploadBytesPerSec);
            NetDownValueText.Text = FormatSpeed(metrics.NetDownloadBytesPerSec);
        }
        finally
        {
            _isPollingHardware = false;
        }
    }

    private static string FormatSpeed(double bytesPerSec)
    {
        var kb = bytesPerSec / AppConstants.Unit.BytesPerKilobyte;
        if (kb >= AppConstants.Unit.BytesPerKilobyte) return $"{kb / AppConstants.Unit.BytesPerKilobyte:0.1} MB/s";
        else return $"{kb:0} KB/s";
    }
}