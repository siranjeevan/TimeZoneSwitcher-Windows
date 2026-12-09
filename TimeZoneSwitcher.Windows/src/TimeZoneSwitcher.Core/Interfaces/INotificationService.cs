namespace TimeZoneSwitcher.Core.Interfaces;

public interface INotificationService
{
    void ShowTimezoneSwitched(string displayName, string ianaId, string utcOffset);
    void ShowTimezoneSwitchFailed(string displayName, string errorMessage);
    void ShowPermissionUnavailable(string details);
    void ShowInfo(string title, string message);
}

public interface IStartupService
{
    Task<bool> IsStartupEnabledAsync();
    Task SetStartupEnabledAsync(bool enabled);
}
