using System.IO;
using System.Windows;
using System.Windows.Controls;
using YUK1.Services;

namespace YUK1.Views.Controls;

public partial class SettingsOverlay : UserControl
{
    private IConfigurationService? _configService;
    private IThemeService? _themeService;
    private IAppLifecycleService? _appLifecycle;

    private bool _isInitializing;

    public SettingsOverlay()
    {
        InitializeComponent();
    }

    public void Initialize(IConfigurationService configService, IThemeService themeService, IAppLifecycleService appLifecycle)
    {
        _configService = configService;
        _themeService = themeService;
        _appLifecycle = appLifecycle;
        
        _appLifecycle.AllowedAppsChanged += RefreshAppList;
        RefreshAppList();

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

    private void RefreshAppList()
    {
        if (_configService == null) return;

        AllowedAppsItemsControl.ItemsSource = null;
        AllowedAppsItemsControl.ItemsSource = _configService?.Settings.Security.AllowedApps.ToList();
    }

    private void BrowseExeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_appLifecycle == null) return;

        string? selectedPath = _appLifecycle.PickExecutableFile();
        if(!string.IsNullOrWhiteSpace(selectedPath))
        {
            AppPathInput.Text = selectedPath;
            if (string.IsNullOrWhiteSpace(AppAliasInput.Text))
                AppAliasInput.Text = Path.GetFileNameWithoutExtension(selectedPath).ToLowerInvariant();
        }
    }

    private async void AddAppButton_Click(object sender, RoutedEventArgs e)
    {
        if (_appLifecycle == null) return;

        var (success, _) = await _appLifecycle.RegisterAppAsync(AppAliasInput.Text, AppPathInput.Text);
        if (success)
        {
            AppAliasInput.Clear();
            AppPathInput.Clear();
        }
    }

    private async void RemoveAppButton_Click(object sender, RoutedEventArgs e)
    {
        if (_appLifecycle == null) return;

        if (sender is Button btn && btn.Tag is string alias && !string.IsNullOrWhiteSpace(alias))
            await _appLifecycle.RemoveAppAsync(alias);
    }
}
