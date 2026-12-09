using System.Collections;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Windows;
using YUK1.Constants;

namespace YUK1.Services;

public class ThemeService : IThemeService
{
    private const string ThemeResourcePrefix = "resources/themes/";
    private const string BamlExtension = ".baml";

    public string CurrentTheme { get; private set; } = AppConstants.Defaults.ThemeName;

    public IReadOnlyList<string> GetAvailableThemes()
    {
        var themes = new List<string>();
        
        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream($"{asm.GetName().Name}.g.resources");
        if (stream != null)
        {
            using var reader = new ResourceReader(stream);
            foreach (DictionaryEntry entry in reader)
            {
                if (entry.Key is string key)
                {
                    if (key.StartsWith(ThemeResourcePrefix, StringComparison.OrdinalIgnoreCase) && key.EndsWith(BamlExtension, StringComparison.OrdinalIgnoreCase))
                    {
                        string name = Path.GetFileNameWithoutExtension(key);
                        if (!string.IsNullOrWhiteSpace(name)) themes.Add(name);
                    }
                }
            }
        }
        themes.Sort(StringComparer.OrdinalIgnoreCase);
        if (themes.Count == 0) themes.Add(AppConstants.Defaults.ThemeName);

        return themes;
    }

    public bool ApplyTheme(string themeName)
    {
        if (string.IsNullOrWhiteSpace(themeName)) themeName = AppConstants.Defaults.ThemeName;

        try
        {
            var uri = new Uri($"Resources/Themes/{themeName}.xaml", UriKind.Relative);
            var newDict = new ResourceDictionary { Source = uri };
            var merged = Application.Current.Resources.MergedDictionaries;

            if (merged.Count > 0) merged[0] = newDict;
            else merged.Add(newDict);

            CurrentTheme = themeName;
            return true;
        }
        catch
        {
            themeName = AppConstants.Defaults.ThemeName;
            return false;
        }
    }
}
