using System.CodeDom;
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
using Microsoft.VisualBasic.ApplicationServices;
using YUK1.Constants;
using YUK1.Models;
using YUK1.Services;
using YUK1.Views;

namespace YUK1;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private const int DemoThinkingDelayMs = 600;
    private const int HappyMoodResetDelayMs = 2000;

    private IHardwareMonitorService? _hardwareMonitor;
    private DispatcherTimer? _hardwareTimer;
    private IChatHistoryService? _chatHistory;
    private ResponsePopoverWindow? _popoverWindow;

    private bool _isPollingHardware;
    private bool _allowedClose;

    public MainWindow()
    {
        InitializeComponent();
    }

    public void PrepareForShutdown()
    {
        _allowedClose = true;
        _popoverWindow?.Close();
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
        _popoverWindow?.Hide();
    }

    public void AttachHardwareMonitor(IHardwareMonitorService monitor, int pollIntervalMs)
    {
        _hardwareMonitor = monitor;

        _hardwareTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(pollIntervalMs) };

        IsVisibleChanged += OnWindowVisibilityChanged;

        _hardwareTimer.Tick += OnHardwareTimerTick;
        if (IsVisible) _hardwareTimer.Start();
    }

    public void AttachChatService(IChatHistoryService chatHistory, int popoverAutoCloseSeconds)
    {
        _chatHistory = chatHistory;
        ChatHistoryPanel.BindMessages(chatHistory.Messages);

        _popoverWindow = new ResponsePopoverWindow(popoverAutoCloseSeconds);
        LocationChanged += OnLocationChanged;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowedClose)
        {
            e.Cancel = true;
            Hide();
            _popoverWindow?.Hide();
        }
        base.OnClosing(e);
    }

    private void WidgetRoot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void ChatHistoryToggleButton_Click(object sender, RoutedEventArgs e)
    {
        ChatHistoryPanel.Visibility = ChatHistoryToggleButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }
                        
    private async void SendButton_Click(object sender, RoutedEventArgs e) => await SubmitUserMessageAsync();

    private async void ChatInputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await SubmitUserMessageAsync();
        }
    }

    private async Task SubmitUserMessageAsync()
    {
        string userText = ChatInputBox.Text.Trim();
        if (string.IsNullOrEmpty(userText)) return;
        ChatInputBox.Clear();

        _chatHistory?.AddMessage(ChatRole.User, userText);

        PixelFace.SetMood(PixelMood.Thinking);
        await Task.Delay(DemoThinkingDelayMs);

        string demoRely = $"Command taken: \"{userText}\". (Ready to attach Ollama in Session 6!)";
        _chatHistory?.AddMessage(ChatRole.Assistant, demoRely);

        _popoverWindow?.ShowResponse(this, demoRely);

        PixelFace.SetMood(PixelMood.Happy);
        await Task.Delay(HappyMoodResetDelayMs);
        PixelFace.SetMood(PixelMood.Idle);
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

    private void OnLocationChanged(object? sender, EventArgs e)
    {
        _popoverWindow?.UpdatePositionNear(this);
    }

    private static string FormatSpeed(double bytesPerSec)
    {
        var kb = bytesPerSec / AppConstants.Unit.BytesPerKilobyte;
        if (kb >= AppConstants.Unit.BytesPerKilobyte) return $"{kb / AppConstants.Unit.BytesPerKilobyte:0.1} MB/s";
        else return $"{kb:0} KB/s";
    }
}