using YUK1.Constants;
using YUK1.Models;

namespace YUK1.Services;

public class PixelExpressionEngine : IPixelExpressionEngine
{
    private const int MaxEyeOffset = 2;
    private const double DeadZoneRadius = 40.0f;

    // Idle Expression
    private const int IdleEyeBaseRow = 5;
    private const int IdleLeftEyeCol = 3;
    private const int IdleRightEyeCol = 10;
    private const int IdleBlinkRowOffset = 3;
    private const int IdleEyeHeight = 6;
    private const int BlinkEyeHeight = 1;

    // Thinking Expresion
    private const int ThinkingDotCount = 3;
    private const int ThinkingDotStartCol = 3;
    private const int ThinkingDotSpacing = 4;
    private const int ThinkingDotActiveRow = 6;
    private const int ThinkingDotIdleRow = 7;
    private const int ThinkingDotSize = 2;

    // Happy Expression
    private const int HappyEyeBaseRow = 7;
    private const int HappyLeftEyeCol = 3;
    private const int HappyRightEyeCol = 10;

    // Warning Expression
    private const int WarningCol = 7;
    private const int WarningStemTopRow = 3;
    private const int WarningStemHeight = 7;
    private const int WarningDotTopRow = 11;
    private const int WarningDotHeight = 2;

    // Error Expression
    private const int ErrorEyeTopRow = 6;
    private const int ErrorLeftEyeCol = 3;
    private const int ErrorRightEyeCol = 9;
    private const int ErrorCrossSize = 4;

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

        var frame = new PixelFrame(AppConstants.Led.GridSize);
        switch (mood)
        {
            case PixelMood.Idle:
                frame.ColorResourceKey = AppConstants.ThemeKeys.MoonlightBlue;
                DrawIdleFace(frame, eyeOffsetX, eyeOffsetY, isBlinking);
                break;

            case PixelMood.Thinking:
                frame.ColorResourceKey = AppConstants.ThemeKeys.DreamLilac;
                DrawThinkingFace(frame, animationTick);
                break;

            case PixelMood.Happy:
                frame.ColorResourceKey = AppConstants.ThemeKeys.Success;
                DrawHappyFace(frame, eyeOffsetX, eyeOffsetY);
                break;

            case PixelMood.Warning:
                frame.ColorResourceKey = AppConstants.ThemeKeys.Warning;
                DrawWarningFace(frame);
                break;

            case PixelMood.Error:
                frame.ColorResourceKey = AppConstants.ThemeKeys.Danger;
                DrawErrorFace(frame);
                break;

            default:
                frame.ColorResourceKey = AppConstants.ThemeKeys.MoonlightBlue;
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
            SetPixel(frame, topRow + r, leftCol + 2);
        }
        if (height > 1)
        {
            // Turn on two more pixels in middle col (leftCol + 1), one top and one botton
            SetPixel(frame, topRow - 1, leftCol + 1);
            SetPixel(frame, topRow + height, leftCol + 1);
        }
    }

    private void DrawHappyEye(PixelFrame frame, int baseRow, int col)
    {
        SetPixel(frame, baseRow, col + 1);
        SetPixel(frame, baseRow + 1, col);
        SetPixel(frame, baseRow + 1, col + 2);
    }

    private void DrawErrorEye(PixelFrame frame, int topRow, int col)
    {
        for (int i = 0; i < ErrorCrossSize; i++)
        {
            SetPixel(frame, topRow + i, col + i);
            SetPixel(frame, topRow + i, col + (ErrorCrossSize - 1) - i);
        }
    }

    private void DrawIdleFace(PixelFrame frame, int offsetX, int offsetY, bool isBlinking)
    {
        int baseRow = IdleEyeBaseRow + offsetY;
        int leftCol = IdleLeftEyeCol + offsetX;
        int rightCol = IdleRightEyeCol + offsetX;

        if (isBlinking)
        {
            DrawVerticalCapsuleEye(frame, baseRow + IdleBlinkRowOffset, leftCol, BlinkEyeHeight);
            DrawVerticalCapsuleEye(frame, baseRow + IdleBlinkRowOffset, rightCol, BlinkEyeHeight);
        }
        else
        {
            DrawVerticalCapsuleEye(frame, baseRow, leftCol, IdleEyeHeight);
            DrawVerticalCapsuleEye(frame, baseRow, rightCol, IdleEyeHeight);
        }
    }

    private void DrawThinkingFace(PixelFrame frame, int animationTick)
    {
        int activeDot = animationTick % ThinkingDotCount;
        for (int i = 0; i < ThinkingDotCount; i++)
        {
            int col = ThinkingDotStartCol + i * ThinkingDotSpacing;
            int row = (i == activeDot) ? ThinkingDotActiveRow : ThinkingDotIdleRow;
            DrawVerticalCapsuleEye(frame, row, col, ThinkingDotSize);
        }
    }

    private void DrawHappyFace(PixelFrame frame, int offsetX, int offsetY)
    {
        int baseRow = HappyEyeBaseRow + offsetY;
        int leftCol = HappyLeftEyeCol + offsetX;
        int rightCol = HappyRightEyeCol + offsetX;

        DrawHappyEye(frame, baseRow, leftCol);
        DrawHappyEye(frame, baseRow, rightCol);
    }

    private void DrawWarningFace(PixelFrame frame)
    {
        DrawVerticalCapsuleEye(frame, WarningStemTopRow, WarningCol, WarningStemHeight);
        DrawVerticalCapsuleEye(frame, WarningDotTopRow, WarningCol, WarningDotHeight);
    }

    private void DrawErrorFace(PixelFrame frame)
    {
        DrawErrorEye(frame, ErrorEyeTopRow, ErrorLeftEyeCol);
        DrawErrorEye(frame, ErrorEyeTopRow, ErrorRightEyeCol);
    }
}
