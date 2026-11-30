using YUK1.Models;

namespace YUK1.Services;

public class PixelExpressionEngine : IPixelExpressionEngine
{
    private const int GridSize = 16;
    private const int MaxEyeOffset = 2;
    private const double DeadZoneRadius = 40.0f;

    public (int OffsetX, int OffsetY) CalculateEyeOffset(double cursorX, double cursorY, double faceCenterX, double faceCenterY)
    {
        double dx = cursorX - faceCenterX;
        double dy = cursorY - faceCenterY;

        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance < DeadZoneRadius) return (0, 0);

        double nx = dx / distance;
        double ny = dy / distance;

        int offsetX = Math.Clamp((int)Math.Round(nx * MaxEyeOffset), -MaxEyeOffset, MaxEyeOffset);
        int offsetY = Math.Clamp((int)Math.Round(ny * MaxEyeOffset), -MaxEyeOffset, MaxEyeOffset);

        return (offsetX, offsetY);
    }

    public PixelFrame BuildFrame(PixelMood mood, int eyeOffsetX, int eyeOffsetY, bool isBlinking, int animationTick)
    {
        eyeOffsetX = Math.Clamp(eyeOffsetX, -MaxEyeOffset, MaxEyeOffset);
        eyeOffsetY = Math.Clamp(eyeOffsetY, -MaxEyeOffset, MaxEyeOffset);

        var frame = new PixelFrame(GridSize);
        switch (mood)
        {
            case PixelMood.Idle:
                frame.ColorResourceKey = "MoonlightBlueBrush";
                DrawIdleFace(frame, eyeOffsetX, eyeOffsetY, isBlinking);
                break;

            case PixelMood.Thinking:
                frame.ColorResourceKey = "DreamLilacBrush";
                DrawThinkingFace(frame, animationTick);
                break;

            case PixelMood.Happy:
                frame.ColorResourceKey = "SuccessBrush";
                DrawHappyFace(frame, eyeOffsetX, eyeOffsetY);
                break;

            case PixelMood.Warning:
                frame.ColorResourceKey = "WarningBrush";
                DrawWarningFace(frame);
                break;

            case PixelMood.Error:
                frame.ColorResourceKey = "DangerBrush";
                DrawErrorFace(frame);
                break;

            default:
                frame.ColorResourceKey = "MoonlightBlueBrush";
                break;
        }

        return frame;
    }

    private void SetPixel(PixelFrame frame, int row, int col)
    {
        if (row >= 0 && row < frame.Size && col >= 0 && col < frame.Size)
            frame.Pixels[row, col] = true;
    }

    private void DrawVerticalCapsuleEye(PixelFrame frame, int topRow, int leftCol, int height)
    {
        for (int r = 0; r < height; r++)
        {
            SetPixel(frame, topRow + r, leftCol);
            SetPixel(frame, topRow + r, leftCol + 1);
        }
    }

    private void DrawIdleFace(PixelFrame frame, int offsetX, int offsetY, bool isBlinking)
    {
        int baseRow = 5 + offsetY;
        int leftCol = 4 + offsetX;
        int rightCol = 10 + offsetX;

        if (isBlinking)
        {
            DrawVerticalCapsuleEye(frame, baseRow + 3, leftCol, height: 1);
            DrawVerticalCapsuleEye(frame, baseRow + 3, rightCol, 1);
        }
        else
        {
            DrawVerticalCapsuleEye(frame, baseRow, leftCol, height: 6);
            DrawVerticalCapsuleEye(frame, baseRow, rightCol, height: 6);
        }
    }

    private void DrawThinkingFace(PixelFrame frame, int animationTick)
    {
        int activeDot = animationTick % 3;
        for (int i = 0; i < 3; i++)
        {
            int col = 3 + i * 4;
            int row = (i == activeDot) ? 6 : 7;
            DrawVerticalCapsuleEye(frame, row, col, height: 2);
        }
    }

    private void DrawHappyFace(PixelFrame frame, int offsetX, int offsetY)
    {
        int baseRow = 7 + offsetY;
        int leftCol = 3 + offsetX;
        int rightCol = 10 + offsetX;

        foreach (int col in new[] { leftCol, rightCol })
        {
            SetPixel(frame, baseRow, col + 1);
            SetPixel(frame, baseRow + 1, col);
            SetPixel(frame, baseRow + 1, col + 2);
        }
    }

    private void DrawWarningFace(PixelFrame frame)
    {
        DrawVerticalCapsuleEye(frame, topRow: 3, leftCol: 7, height: 7);
        DrawVerticalCapsuleEye(frame, topRow: 11, leftCol: 7, height: 2);
    }

    private void DrawErrorFace(PixelFrame frame)
    {
        int topRow = 6;
        int leftCol = 3;
        int rightCol = 9;

        for (int i = 0; i < 4; i++)
        {
            foreach (int col in new[] { leftCol, rightCol })
            {
                SetPixel(frame, topRow + i, col + 1);
                SetPixel(frame, topRow + i, col + 3 - i);
            }
        }
    }
}
