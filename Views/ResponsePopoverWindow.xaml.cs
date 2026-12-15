using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using YUK1.Constants;
using YUK1.Services;


namespace YUK1.Views;

public partial class ResponsePopoverWindow : Window
{
    private IAppLifecycleService? _appLifecycle;

    private readonly DispatcherTimer _autoCloseTimer;

    private Action? _onConfirmAction;
    private Action? _onCancelAction;
    private Action<string>? _onAppRegistration;

    public ResponsePopoverWindow(int autoCloseSeconds)
    {
        InitializeComponent();

        _autoCloseTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(autoCloseSeconds)
        };
        _autoCloseTimer.Tick += OnAutoCloseTimerTick;
    }

    public void ShowResponse(Window ownerWidget, string message)
    {
        ResponseTextBlock.Text = message;

        ConfirmationPanel.Visibility = Visibility.Collapsed;
        AppRegistrationPanel.Visibility = Visibility.Collapsed;
        DismissHintText.Text = "Click to close";

        Show();
        UpdateLayout();
        UpdatePositionNear(ownerWidget);

        _autoCloseTimer.Stop();
        _autoCloseTimer.Start();
    }

    public void ShowConfirmation(Window ownerWidget, string message, string actionSummary, Action onConfirm, Action? onCancel = null)
    {
        ResponseTextBlock.Text = message;
        ActionSummaryText.Text = actionSummary;

        _onConfirmAction = onConfirm;
        _onCancelAction = onCancel;

        ConfirmationPanel.Visibility = Visibility.Visible;
        AppRegistrationPanel.Visibility = Visibility.Collapsed;

        _autoCloseTimer.Stop();
        
        Show();
        UpdateLayout();
        UpdatePositionNear(ownerWidget);
    }

    public void UpdatePositionNear(Window ownerWidget)
    {
        if (!IsVisible || !ownerWidget.IsVisible) return;

        var screenPos = ownerWidget.PointToScreen(new Point(0, 0));
        var rawArea = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)screenPos.X, (int)screenPos.Y)).WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(ownerWidget);

        var workLeft = rawArea.Left / dpi.DpiScaleX;
        var workRight = rawArea.Right / dpi.DpiScaleX;
        var workTop = rawArea.Top / dpi.DpiScaleY;
        var workBottom = rawArea.Bottom / dpi.DpiScaleY;

        var rightX = ownerWidget.Left + ownerWidget.ActualWidth + AppConstants.Popover.GapFromWidget;
        if (rightX + ActualWidth <= workRight) Left = rightX;
        else Left = ownerWidget.Left - ActualWidth - AppConstants.Popover.GapFromWidget;
        Left = Math.Clamp(Left, workLeft, Math.Max(workLeft, workRight - ActualWidth));

        Top = Math.Clamp(ownerWidget.Top, workTop, Math.Max(workTop, workBottom - ActualHeight));
    }

    public void ShowAppRegistration(Window ownerWidget, string? suggestedAlias, IAppLifecycleService appLifecycle, Action<string> onComplete, Action? onCancel = null)
    {
        _appLifecycle = appLifecycle;
        _onAppRegistration = onComplete;
        _onCancelAction = onCancel;

        AppRegistrationPanel.Visibility = Visibility.Visible;
        ConfirmationPanel.Visibility = Visibility.Collapsed;

        ResponseTextBlock.Text = "Register a new allowed app:";
        DismissHintText.Text = "Drop .exe file";
        PopupAliasInput.Text = suggestedAlias ?? "";
        PopupExePathInput.Clear();

        _autoCloseTimer.Stop();
        
        Show();
        UpdateLayout();
        UpdatePositionNear(ownerWidget);
    }

    private void PopoverRoot_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
            e.Effects = DragDropEffects.Copy;
    }

    private void PopoverRoot_Drop(object sender, DragEventArgs e)
    {
        var files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (files == null || files.Length == 0) return;

        PopupExePathInput.Text = files[0];
        if (string.IsNullOrWhiteSpace(PopupAliasInput.Text))
            PopupAliasInput.Text = Path.GetFileNameWithoutExtension(files[0]).ToLowerInvariant();
    }

    private void OnAutoCloseTimerTick(object? sender, EventArgs e)
    {
        _autoCloseTimer.Stop();
        Hide();
    }

    private void PopoverRoot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ConfirmationPanel.Visibility == Visibility.Visible || AppRegistrationPanel.Visibility == Visibility.Visible) return;
        _autoCloseTimer.Stop();
        Hide();
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        _autoCloseTimer.Stop();
        Hide();
        _onConfirmAction?.Invoke();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _autoCloseTimer.Stop();
        Hide();
        _onCancelAction?.Invoke();
    }

    private void PopupBrowseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_appLifecycle == null) return;

        var file = _appLifecycle.PickExecutableFile();
        if (!string.IsNullOrWhiteSpace(file))
         {   
            PopupExePathInput.Text = file;
            if (string.IsNullOrWhiteSpace(PopupAliasInput.Text))
                PopupAliasInput.Text = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
         }
    }

    private async void PopupSaveAppButton_Click(object sender, RoutedEventArgs e)
    {
        if (_appLifecycle == null) return;

        var (ok, msg) = await _appLifecycle.RegisterAppAsync(PopupAliasInput.Text, PopupExePathInput.Text);
        if (ok)
        {
            AppRegistrationPanel.Visibility = Visibility.Collapsed;
            _onAppRegistration?.Invoke(msg);
        }
        else if (!ok)
        {
            ResponseTextBlock.Text = msg;
        }
    }
}