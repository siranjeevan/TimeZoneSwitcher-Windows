namespace TimeZoneSwitcher.Core.Models;

public enum AppThemeMode
{
    System,
    Light,
    Dark
}

public sealed record AppSettingsData
{
    public AppThemeMode Theme { get; init; } = AppThemeMode.System;
    public string AccentColor { get; init; } = "System";
    public bool Use24HourFormat { get; init; }
    public bool ShowSeconds { get; init; } = true;
    public bool ShowDate { get; init; } = true;
    public bool ShowUtcOffset { get; init; } = true;
    public bool LaunchAtStartup { get; init; } = true;
    public bool MinimizeToTray { get; init; } = true;
    public bool CloseToTray { get; init; } = true;
    public bool StartMinimized { get; init; }
    public bool ShowNotifications { get; init; } = true;
    public bool ConfirmBeforeSwitching { get; init; }
    public bool ShowDaylightSavingInfo { get; init; } = true;
    public bool ShowTimezoneIdentifiers { get; init; } = true;
    public bool ShowTaskbarClockBar { get; init; } = true;
    public bool HideActiveFromTaskbarBar { get; init; } = true;
}
