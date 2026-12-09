namespace YUK1.Services;

public interface IThemeService
{
    public string CurrentTheme { get; }
    public IReadOnlyList<string> GetAvailableThemes();
    public bool ApplyTheme(string themeName);
}
