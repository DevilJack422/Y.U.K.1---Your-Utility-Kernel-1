using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using YUK1.Models;
using YUK1.Services;
using YUK1.Constants;

namespace YUK1.Views.Controls;

public partial class PixelFaceControl : UserControl
{
    private const int AnimationIntervalMs = 100;
    private const int BlinkCycleTicks = 40;
    private const int BlinkDurationTicks = 2;
    private const int ThinkingAnimationDivisor = 4;
    private const double LedCellMargin = 0.5;
    private const double LedCellCornerRadius = 0.8;

    private readonly IPixelExpressionEngine _engine = new PixelExpressionEngine();
    private readonly Border[,] _cells = new Border[AppConstants.Led.GridSize, AppConstants.Led.GridSize];
    private readonly DispatcherTimer _timer;

    private PixelMood _currentMood;
    private Brush _offBrush;
    private int _tickCount;

    public PixelFaceControl()
    {
        InitializeComponent();

        _offBrush = TryFindResource(AppConstants.ThemeKeys.LedPixelOff) as Brush ?? Brushes.Transparent;

        InitializeLedGrid();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(AnimationIntervalMs)
        };
        _timer.Tick += OnTimerTick;

        IsVisibleChanged += OnVisibility;
        RenderFrame(_engine.BuildFrame(_currentMood, 0, 0, false, 0));
    }

    public void SetMood(PixelMood mood)
    {
        _currentMood = mood;
        _tickCount = 0;
        RenderFrame(_engine.BuildFrame(_currentMood, 0, 0, false, 0));
    }

    private void InitializeLedGrid()
    {
        LedGrid.Children.Clear();
        for (int r = 0; r < AppConstants.Led.GridSize; r++)
        {
            for (int c = 0; c < AppConstants.Led.GridSize; c++)
            {
                var cell = new Border
                {
                    Background = _offBrush,
                    Margin = new Thickness(LedCellMargin),
                    CornerRadius = new CornerRadius(LedCellCornerRadius)
                };

                _cells[r, c] = cell;
                LedGrid.Children.Add(cell);
            }
        }
    }

    private void OnVisibility(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible) _timer.Start();
        else _timer.Stop();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        _tickCount++;
        bool isBlinking = (_tickCount % BlinkCycleTicks) < BlinkDurationTicks;

        int offsetX = 0;
        int offsetY = 0;

        try
        {
            if (ActualWidth > 0 && ActualHeight > 0)
            {
                var mousePos = System.Windows.Forms.Control.MousePosition;
                var center = PointToScreen(new Point(ActualWidth / 2, ActualHeight / 2));
                var offset = _engine.CalculateEyeOffset(mousePos.X, mousePos.Y, center.X, center.Y);

                offsetX = offset.OffsetX;
                offsetY = offset.OffsetY;
            }
        }
        catch(InvalidOperationException)
        {
            
        }

        var frame = _engine.BuildFrame(_currentMood, offsetX, offsetY, isBlinking, _tickCount / ThinkingAnimationDivisor);
        RenderFrame(frame);
    }

    private void RenderFrame(PixelFrame frame)
    {
        var onBrush = TryFindResource(frame.ColorResourceKey) as Brush ?? Brushes.LightBlue;
        var offBrush = TryFindResource(AppConstants.ThemeKeys.LedPixelOff) as Brush ?? _offBrush;

        for (int r = 0; r < AppConstants.Led.GridSize; r++)
        {
            for (int c = 0; c < AppConstants.Led.GridSize; c++)
            {
                var targetBrush = frame.Pixels[r, c] ? onBrush : offBrush;
                if (_cells[r, c].Background != targetBrush)
                    _cells[r, c].Background = targetBrush;
            }
        }
    }
}
