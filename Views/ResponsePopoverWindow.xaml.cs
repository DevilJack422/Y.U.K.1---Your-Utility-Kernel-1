using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using YUK1.Constants;


namespace YUK1.Views;

public partial class ResponsePopoverWindow : Window
{
    private readonly DispatcherTimer _autoCloseTimer;
    private Action? _onConfirmAction;
    private Action? _onCancelAction;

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

    private void OnAutoCloseTimerTick(object? sender, EventArgs e)
    {
        _autoCloseTimer.Stop();
        Hide();
    }

    private void PopoverRoot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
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
}