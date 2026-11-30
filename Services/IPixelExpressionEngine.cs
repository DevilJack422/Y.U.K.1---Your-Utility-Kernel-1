using YUK1.Models;

namespace YUK1.Services;

public interface IPixelExpressionEngine
{
    public (int OffsetX, int OffsetY) CalculateEyeOffset(double cursorX, double cursorY, double faceCenterX, double faceCenterY);
    public PixelFrame BuildFrame(PixelMood mood, int eyeOffsetX, int eyeOffsetY, bool isBlinking, int animationTick);
}
