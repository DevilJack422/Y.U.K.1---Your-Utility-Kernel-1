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

    public PixelFrame(int size = 16, string colorResourceKey = "MoonlightBlueBrush")
    {
        Size = size;
        ColorResourceKey = colorResourceKey;
        Pixels = new bool[size, size];
    }

}

public class PixelExpression
{

}
