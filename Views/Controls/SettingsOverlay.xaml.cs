using System.Windows.Controls;
using YUK1.Services;

namespace YUK1.Views.Controls;

public partial class SettingsOverlay : UserControl
{
    private IConfigurationService? _configService;
    private IThemeService? _themeService;
    private bool _isInitializing;

    public SettingsOverlay()
    {
        InitializeComponent();
    }

    public void Initialize(IConfigurationService configService, IThemeService themeService)
    {
        _configService = configService;
        _themeService = themeService;

        _isInitializing = true;
        var themes = themeService.GetAvailableThemes();
        ThemeComboBox.ItemsSource = themes;

        foreach (var theme in themes)
        {
            if (theme.Equals(configService.Settings
            .Widget.CurrentTheme, StringComparison.OrdinalIgnoreCase))
            {
                ThemeComboBox.SelectedItem = theme;
                break;
            }
        }
        ThemeComboBox.SelectionChanged += OnThemeSelectionChanged;
        _isInitializing = false;
    }

    private async void OnThemeSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _themeService == null || _configService == null) return;

        if (ThemeComboBox.SelectedItem is string selectedTheme)
        {
            _themeService.ApplyTheme(selectedTheme);
            _configService.Settings.Widget.CurrentTheme = selectedTheme;
            await _configService.SaveAsync();
        }
    }
}
