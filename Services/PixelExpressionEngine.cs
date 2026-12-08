using YUK1.Constants;
using YUK1.Models;

namespace YUK1.Services;

public class PixelExpressionEngine : IPixelExpressionEngine
{
    private const int MaxEyeOffset = 4;
    private const double DeadZoneRadius = 40.0f;

    // Idle Expression
    private const int IdleEyeWidth = 4;
    private const int IdleEyeBaseRow = 10;
    private const int IdleLeftEyeCol = 8;
    private const int IdleRightEyeCol = 20;
    private const int IdleBlinkRowOffset = 5;
    private const int IdleEyeHeight = 12;
    private const int BlinkEyeHeight = 2;

    // Thinking Expresion
    private const int ThinkingDotCount = 3;
    private const int ThinkingDotStartCol = 7;
    private const int ThinkingDotSpacing = 7;
    private const int ThinkingDotActiveRow = 11;
    private const int ThinkingDotIdleRow = 14;
    private const int ThinkingDotSize = 4;

    // Happy Expression
    private const int HappyEyeWidth = 7;
    private const int HappyEyeBaseRow = 14;
    private const int HappyLeftEyeCol = 6;
    private const int HappyRightEyeCol = 19;

    // Warning Expression
    private const int WarningCol = 14;
    private const int WarningWidth = 4;
    private const int WarningStemTopRow = 7;
    private const int WarningStemHeight = 13;
    private const int WarningDotTopRow = 21;
    private const int WarningDotHeight = 4;

    // Error Expression
    private const int ErrorEyeTopRow = 12;
    private const int ErrorLeftEyeCol = 6;
    private const int ErrorRightEyeCol = 18;
    private const int ErrorCrossSize = 8;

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

    private void DrawRoundCapsule(PixelFrame frame, int topRow, int leftCol, int height, int width)
    {
        for (int r = 0; r < height; r++)
        {
            for (int c = 0; c < width; c++)
            {
                if (height >= 4 && width >= 4)
                {
                    if ((r == 0 || r == height - 1) && (c == 0 || c == width - 1))
                    {
                        continue;
                    }
                }
                SetPixel(frame, topRow + r, leftCol + c);
            }
        }
    }

    private void DrawHappyEye(PixelFrame frame, int baseRow, int leftCol)
    {
        for (int dx = 0; dx < HappyEyeWidth; dx++)
        {
            int dy = 0;
            if (dx == 2 || dx == 3 || dx == 4) dy = 0;
            else if (dx == 1 || dx == 5) dy = 1;
            else if (dx == 0 || dx == 6) dy = 2;

            SetPixel(frame, baseRow + dy, leftCol + dx);
            SetPixel(frame, baseRow + dy + 1, leftCol + dx);
        }
    }

    private void DrawErrorEye(PixelFrame frame, int topRow, int leftCol)
    {
        for (int r = 0; r < ErrorCrossSize; r++)
        {
            for (int c = 0; c < ErrorCrossSize; c++)
            {
                if (Math.Abs(r - c) <= 1 || Math.Abs(r + c - (ErrorCrossSize - 1)) <= 1)
                {
                    SetPixel(frame, topRow + r, leftCol + c);
                }
            }
        }
    }

    private void DrawIdleFace(PixelFrame frame, int offsetX, int offsetY, bool isBlinking)
    {
        int baseRow = IdleEyeBaseRow + offsetY;
        int leftCol = IdleLeftEyeCol + offsetX;
        int rightCol = IdleRightEyeCol + offsetX;

        if (isBlinking)
        {
            DrawRoundCapsule(frame, baseRow + IdleBlinkRowOffset, leftCol, BlinkEyeHeight, IdleEyeWidth);
            DrawRoundCapsule(frame, baseRow + IdleBlinkRowOffset, rightCol, BlinkEyeHeight, IdleEyeWidth);
        }
        else
        {
            DrawRoundCapsule(frame, baseRow, leftCol, IdleEyeHeight, IdleEyeWidth);
            DrawRoundCapsule(frame, baseRow, rightCol, IdleEyeHeight, IdleEyeWidth);
        }
    }

    private void DrawThinkingFace(PixelFrame frame, int animationTick)
    {
        int activeDot = animationTick % ThinkingDotCount;
        for (int i = 0; i < ThinkingDotCount; i++)
        {
            int col = ThinkingDotStartCol + i * ThinkingDotSpacing;
            int row = (i == activeDot) ? ThinkingDotActiveRow : ThinkingDotIdleRow;
            DrawRoundCapsule(frame, row, col, ThinkingDotSize, ThinkingDotSize);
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
        DrawRoundCapsule(frame, WarningStemTopRow, WarningCol, WarningStemHeight, WarningWidth);
        DrawRoundCapsule(frame, WarningDotTopRow, WarningCol, WarningDotHeight, WarningWidth);
    }

    private void DrawErrorFace(PixelFrame frame)
    {
        DrawErrorEye(frame, ErrorEyeTopRow, ErrorLeftEyeCol);
        DrawErrorEye(frame, ErrorEyeTopRow, ErrorRightEyeCol);
    }
}
