namespace YUK1.Constants;

public static class AppConstants
{
    public const string AppName = "YUK1";

    public static class Led
    {
        public const int GridSize = 32;
    }

    public static class Unit
    {
        public const double BytesPerKilobyte = 1024.0;
        public const double BytesPerGigabyte = 1024.0 * 1024.0 * 1024.0;
    }

    public static class Defaults
    {
        public const string OllamaBaseUrl = "http://localhost:11434";
        public const string OllamaModel = "qwen2.5:3b";
        public const string Hotkey = "Alt+Space";
        public const string OllamaKeepAlive = "5m";
        public const string ThemeName = "MidnightLavender";
        public const int OllamaTimeoutSeconds = 60;
        public const int HardwarePollIntervalMs = 1500;
        public const int HardwareBackgroundPollMs = 5000;
        public const int PopoverAutoCloseSeconds = 10;
    }

    public static class ThemeKeys
    {
        public const string MoonlightBlue = "MoonlightBlueBrush";
        public const string DreamLilac = "DreamLilacBrush";
        public const string Success = "SuccessBrush";
        public const string Warning = "WarningBrush";
        public const string Danger = "DangerBrush";
        public const string LedPixelOff = "LedPixelOffBrush";
    }

    public static class Chat
    {
        public const int MaxHistoryMessages = 50; // Limit 50 messages in RAM
    }

    public static class Popover
    {
        public const double GapFromWidget = 8.0; // Gap between widget and popover
    }

    public static class Tools
    {
        public const string GetSummary = "GetSummary";
        public const string OpenApp = "OpenApp";
        public const string CloseApp = "CloseApp";
        public const string ToggleDarkMode = "ToggleDarkMode";
        public const string ChangeTheme = "ChangeTheme";
        public const string AddAllowedApp = "AddAllowedApp";
    }

    public static class OllamaEndPoint
    {
        public const string Tags = "/api/tags";
        public const string Chat = "/api/chat";
    }
}
