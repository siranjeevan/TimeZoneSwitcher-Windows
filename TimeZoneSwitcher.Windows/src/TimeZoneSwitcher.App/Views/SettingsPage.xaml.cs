using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TimeZoneSwitcher.App.ViewModels;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace TimeZoneSwitcher.App.Views;

public sealed partial class SettingsPage : Page
{
    private readonly AppStateService _state;
    private readonly ISettingsRepository _settingsRepo;
    private bool _isLoading = true;

    public SettingsPage()
    {
        _state = App.GetRequiredService<AppStateService>();
        _settingsRepo = App.GetRequiredService<ISettingsRepository>();
        InitializeComponent();
        LoadFromSettings(_state.Settings);
    }

    private void LoadFromSettings(AppSettingsData s)
    {
        _isLoading = true;
        ThemeCombo.SelectedIndex = s.Theme switch
        {
            AppThemeMode.Light => 1,
            AppThemeMode.Dark => 2,
            _ => 0
        };

        AccentCombo.SelectedIndex = s.AccentColor switch
        {
            "#0067C0" => 1,
            "#107C10" => 2,
            "#744DA9" => 3,
            _ => 0
        };

        Use24HourToggle.IsOn = s.Use24HourFormat;
        ShowSecondsToggle.IsOn = s.ShowSeconds;
        ShowDateToggle.IsOn = s.ShowDate;
        ShowUtcOffsetToggle.IsOn = s.ShowUtcOffset;
        LaunchAtStartupToggle.IsOn = s.LaunchAtStartup;
        MinimizeToTrayToggle.IsOn = s.MinimizeToTray;
        CloseToTrayToggle.IsOn = s.CloseToTray;
        StartMinimizedToggle.IsOn = s.StartMinimized;
        ShowNotificationsToggle.IsOn = s.ShowNotifications;
        ConfirmSwitchToggle.IsOn = s.ConfirmBeforeSwitching;
        ShowDstInfoToggle.IsOn = s.ShowDaylightSavingInfo;
        ShowIdentifiersToggle.IsOn = s.ShowTimezoneIdentifiers;
        _isLoading = false;
    }

    private async void OnSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoading)
            return;

        var themeTag = (ThemeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "System";
        var accentTag = (AccentCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "System";

        var updated = new AppSettingsData
        {
            Theme = Enum.TryParse<AppThemeMode>(themeTag, out var mode) ? mode : AppThemeMode.System,
            AccentColor = accentTag,
            Use24HourFormat = Use24HourToggle.IsOn,
            ShowSeconds = ShowSecondsToggle.IsOn,
            ShowDate = ShowDateToggle.IsOn,
            ShowUtcOffset = ShowUtcOffsetToggle.IsOn,
            LaunchAtStartup = LaunchAtStartupToggle.IsOn,
            MinimizeToTray = MinimizeToTrayToggle.IsOn,
            CloseToTray = CloseToTrayToggle.IsOn,
            StartMinimized = StartMinimizedToggle.IsOn,
            ShowNotifications = ShowNotificationsToggle.IsOn,
            ConfirmBeforeSwitching = ConfirmSwitchToggle.IsOn,
            ShowDaylightSavingInfo = ShowDstInfoToggle.IsOn,
            ShowTimezoneIdentifiers = ShowIdentifiersToggle.IsOn
        };

        await _state.UpdateSettingsAsync(updated);
    }

    private async void OnClearRecentsClick(object sender, RoutedEventArgs e)
    {
        await _state.ClearRecentsAsync();
        StorageStatusText.Text = "Recent timezone history cleared.";
    }

    private async void OnResetSettingsClick(object sender, RoutedEventArgs e)
    {
        await _settingsRepo.ResetSettingsAsync();
        var fresh = await _settingsRepo.GetSettingsAsync();
        LoadFromSettings(fresh);
        await _state.UpdateSettingsAsync(fresh);
        StorageStatusText.Text = "Preferences reset to defaults.";
    }

    private async void OnExportSettingsClick(object sender, RoutedEventArgs e)
    {
        if (App.MainWindowInstance is null)
            return;

        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = "TimeZoneSwitcher-settings"
        };
        picker.FileTypeChoices.Add("JSON", [".json"]);
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(App.MainWindowInstance));

        var file = await picker.PickSaveFileAsync();
        if (file is null)
            return;

        var json = await _settingsRepo.ExportSettingsJsonAsync();
        await File.WriteAllTextAsync(file.Path, json);
        StorageStatusText.Text = $"Exported settings to {file.Path}";
    }

    private async void OnImportSettingsClick(object sender, RoutedEventArgs e)
    {
        if (App.MainWindowInstance is null)
            return;

        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };
        picker.FileTypeFilter.Add(".json");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(App.MainWindowInstance));

        var file = await picker.PickSingleFileAsync();
        if (file is null)
            return;

        var json = await File.ReadAllTextAsync(file.Path);
        await _settingsRepo.ImportSettingsJsonAsync(json);
        var fresh = await _settingsRepo.GetSettingsAsync();
        LoadFromSettings(fresh);
        await _state.UpdateSettingsAsync(fresh);
        StorageStatusText.Text = $"Imported settings from {file.Path}";
    }
}
