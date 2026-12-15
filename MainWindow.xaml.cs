using System.ComponentModel;
using System.Runtime;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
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
    private const int MoodResetDelayMs = 5000;
    private const int StartupWarningDelayMs = 3000;

    private IHardwareMonitorService? _hardwareMonitor;
    private DispatcherTimer? _hardwareTimer;
    private IChatHistoryService? _chatHistory;
    private ResponsePopoverWindow? _popoverWindow;
    private IOllamaClient? _ollamaClient;
    private ICommandSecurityGuard? _securityGuard;
    private IAppLifecycleService? _appLifecycle;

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
        HideAndTrimMemory();
    }

    public async Task CheckAiConnectionOnStartupAsync()
    {
        if (_ollamaClient == null) return;

        bool ok = await _ollamaClient.CheckHealthAsync();
        if (!ok)
        {
            PixelFace.SetMood(PixelMood.Error);
            _popoverWindow?.ShowResponse(this, "Ollama is not running at localhost:11434!");
            _chatHistory?.AddMessage(ChatRole.System, "Ollama is not running at localhost:11434!");
            await Task.Delay(StartupWarningDelayMs);
            PixelFace.SetMood(PixelMood.Idle);
        }
    }

    public void AttachHardwareMonitor(IHardwareMonitorService monitor, int pollIntervalMs)
    {
        _hardwareMonitor = monitor;

        _hardwareTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(pollIntervalMs) };

        IsVisibleChanged += OnWindowVisibilityChanged;

        _hardwareTimer.Tick += OnHardwareTimerTick;
        if (IsVisible) _hardwareTimer.Start();
    }

    public void AttachChatService(IChatHistoryService chatHistory, int popoverAutoCloseSeconds, IOllamaClient ollamaClient, ICommandSecurityGuard securityGuard)
    {
        _chatHistory = chatHistory;
        ChatHistoryPanel.BindMessages(chatHistory.Messages);
        _ollamaClient = ollamaClient;
        _securityGuard = securityGuard;


        _popoverWindow = new ResponsePopoverWindow(popoverAutoCloseSeconds);
        LocationChanged += OnLocationChanged;
    }

    public void AttachSettingService(IConfigurationService configService, IThemeService themeService, IAppLifecycleService appLifecycle)
    {
        _appLifecycle = appLifecycle;
        SettingsPanel.Initialize(configService, themeService, appLifecycle);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowedClose)
        {
            e.Cancel = true;
            HideAndTrimMemory();
        }
        base.OnClosing(e);
    }

    private void WidgetRoot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void ChatHistoryToggleButton_Click(object sender, RoutedEventArgs e)
    {
        bool wantsOpen = ChatHistoryToggleButton.IsChecked == true;
        SetOverlayState(false, wantsOpen);
    }

    private void SettingsToggleButton_Click(object sender, RoutedEventArgs e)
    {
        bool wantsOpen = SettingsToggleButton.IsChecked == true;
        SetOverlayState(wantsOpen, false);
    }

    private void SetOverlayState(bool showSetting, bool showHistory)
    {
        SettingsToggleButton.IsChecked = showSetting;
        ChatHistoryToggleButton.IsChecked = showHistory;

        SettingsPanel.Visibility = showSetting ? Visibility.Visible : Visibility.Collapsed;
        ChatHistoryPanel.Visibility = showHistory ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnWindowVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible) _hardwareTimer?.Start();
        else _hardwareTimer?.Stop();
    }

    private void OnLocationChanged(object? sender, EventArgs e)
    {
        _popoverWindow?.UpdatePositionNear(this);
    }

    private void OnInteractiveToolCompleted(string message)
    {
        _chatHistory?.AddMessage(ChatRole.Assistant, message);
        _popoverWindow?.ShowResponse(this, message);
        _ = FlashMoodAsync(PixelMood.Happy);
    }

    private void CancelToolRequest()
    {
        _chatHistory?.AddMessage(ChatRole.Assistant, "Canceled executed command!");
        _popoverWindow?.ShowResponse(this, "Canceled executed command!");
        PixelFace.SetMood(PixelMood.Idle);
    }

    private void HideAndTrimMemory()
    {
        Hide();
        _popoverWindow?.Hide();
        _hardwareMonitor?.TrimBackgroundResources();

        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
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

    private async Task SubmitUserMessageAsync()
    {
        if (_ollamaClient == null || _chatHistory == null) return;

        string userText = ChatInputBox.Text.Trim();
        if (string.IsNullOrEmpty(userText)) return;
        ChatInputBox.Clear();

        _chatHistory.AddMessage(ChatRole.User, userText);
        PixelFace.SetMood(PixelMood.Thinking);

        var reply = await _ollamaClient.SendChatAsync(_chatHistory.Messages);
        if (reply.IsError == true)
        {
            _popoverWindow?.ShowResponse(this, reply.Text);
            await FlashMoodAsync(PixelMood.Error);
        }
        else if (reply.PendingTool != null)
        {
            await HandleToolCallAsync(reply.PendingTool);
        }
        else
        {
            _chatHistory?.AddMessage(ChatRole.Assistant, reply.Text);
            _popoverWindow?.ShowResponse(this, reply.Text);
            await FlashMoodAsync(PixelMood.Happy);
        }
    }

    private async Task HandleToolCallAsync(ToolCallRequest tool)
    {
        if (_securityGuard == null || tool == null) return;

        // Branch cancel tools are not in allowed list
        if (!_securityGuard.IsToolAllowed(tool.ToolName))
        {
            _popoverWindow?.ShowResponse(this, $"{tool.ToolName} is not on the AllowedTool list!");
            await FlashMoodAsync(PixelMood.Warning);
            return;
        }

        // Branch for tools need open UI interactiomn popup (ex: Register new allowed app)
        if (TryHandleInteractiveTool(tool)) return;

        // Branch for background tools need user confirmation
        if (_securityGuard.RequiresConfirmation(tool.ToolName))
        {
            _popoverWindow?.ShowConfirmation(
                this,
                "YUK1 wants to execute command",
                _securityGuard.BuildActionSummary(tool),
                onConfirm: async () => await ExecuteApprovedTool(tool),
                onCancel: CancelToolRequest);
            await FlashMoodAsync(PixelMood.Warning);
            return;
        }

        await ExecuteApprovedTool(tool);
        PixelFace.SetMood(PixelMood.Idle);
    }

    private async Task ExecuteApprovedTool(ToolCallRequest tool)
    {
        string result = _securityGuard!.ExecuteSafeTool(tool);

        _chatHistory?.AddMessage(ChatRole.Assistant, result);
        _popoverWindow?.ShowResponse(this, result);

        PixelFace.SetMood(PixelMood.Happy);
        await Task.Delay(MoodResetDelayMs);
        PixelFace.SetMood(PixelMood.Idle);
    }

    private async Task FlashMoodAsync(PixelMood mood)
    {
        PixelFace.SetMood(mood);
        await Task.Delay(MoodResetDelayMs);
        PixelFace.SetMood(PixelMood.Idle);
    }

    private static string FormatSpeed(double bytesPerSec)
    {
        var kb = bytesPerSec / AppConstants.Unit.BytesPerKilobyte;
        if (kb >= AppConstants.Unit.BytesPerKilobyte) return $"{kb / AppConstants.Unit.BytesPerKilobyte:0.1} MB/s";
        else return $"{kb:0} KB/s";
    }

    private bool TryHandleInteractiveTool(ToolCallRequest tool)
    {
        if (_appLifecycle == null) return false;

        if (tool.ToolName.Equals(AppConstants.Tools.AddAllowedApp, StringComparison.OrdinalIgnoreCase))
        {
            _popoverWindow?.ShowAppRegistration(
                this,
                tool.Argument,
                _appLifecycle,
                onComplete: OnInteractiveToolCompleted,
                onCancel: CancelToolRequest);
            return true;
        }

        return false;
    }
}