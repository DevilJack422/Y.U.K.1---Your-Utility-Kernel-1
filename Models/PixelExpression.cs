using YUK1.Constants;

namespace YUK1.Models;

public enum PixelMood
{
    Idle,
    Thinking,
    Happy,
    Warning,
    Error
}

public class PixelFrame
{
    public int Size { get; }
    public bool[,] Pixels { get; }
    public string ColorResourceKey { get; set; }

    public PixelFrame(int size = AppConstants.Led.GridSize, string colorResourceKey = AppConstants.ThemeKeys.MoonlightBlue)
    {
        Size = size;
        ColorResourceKey = colorResourceKey;
        Pixels = new bool[size, size];
    }

}
