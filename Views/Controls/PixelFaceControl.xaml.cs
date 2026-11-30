using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using YUK1.Models;
using YUK1.Services;

namespace YUK1.Views.Controls;

public partial class PixelFaceControl : UserControl
{
    private readonly IPixelExpressionEngine _engine = new PixelExpressionEngine();
    private readonly Border[,] _cells = new Border[16, 16];
    private readonly DispatcherTimer _timer;

    private PixelMood _currentMood;
    private int _tickCount;
    private Brush _offBrush;

    public PixelFaceControl()
    {
        InitializeComponent();

        _offBrush = TryFindResource("LedPixelOffBrush") as Brush ?? Brushes.Transparent;

        InitializeLedGrid();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(100)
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
        for (int r = 0; r < 16; r++)
        {
            for (int c = 0; c < 16; c++)
            {
                var cell = new Border
                {
                    Background = _offBrush,
                    Margin = new Thickness(1),
                    CornerRadius = new CornerRadius(1.5)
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
        bool isBlinking = (_tickCount % 40) < 2;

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

        var frame = _engine.BuildFrame(_currentMood, offsetX, offsetY, isBlinking, _tickCount / 4);
        RenderFrame(frame);
    }

    private void RenderFrame(PixelFrame frame)
    {
        var onBrush = TryFindResource(frame.ColorResourceKey) as Brush ?? Brushes.LightBlue;

        for (int r = 0; r < 16; r++)
        {
            for (int c = 0; c < 16; c++)
            {
                var targetBrush = frame.Pixels[r, c] ? onBrush : _offBrush;
                if (_cells[r, c].Background != targetBrush)
                    _cells[r, c].Background = targetBrush;
            }
        }
    }
}
