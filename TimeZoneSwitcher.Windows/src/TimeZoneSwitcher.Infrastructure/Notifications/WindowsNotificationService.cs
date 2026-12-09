using System.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using TimeZoneSwitcher.Core.Interfaces;

namespace TimeZoneSwitcher.Infrastructure.Notifications;

public sealed class WindowsNotificationService : INotificationService
{
    private readonly ILogger<WindowsNotificationService> _logger;
    private bool _initialized;

    public WindowsNotificationService(ILogger<WindowsNotificationService> logger)
    {
        _logger = logger;
    }

    private void EnsureRegistered()
    {
        if (_initialized)
            return;

        try
        {
            AppNotificationManager.Default.Register();
            _initialized = true;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "AppNotificationManager registration unavailable in current environment.");
        }
    }

    public void ShowTimezoneSwitched(string displayName, string ianaId, string utcOffset)
    {
        ShowToast(
            "Timezone Switched Successfully",
            $"Your system timezone is now {displayName} ({ianaId}, {utcOffset}).");
    }

    public void ShowTimezoneSwitchFailed(string displayName, string errorMessage)
    {
        ShowToast(
            "Timezone Switch Failed",
            $"Could not switch to {displayName}: {errorMessage}");
    }

    public void ShowPermissionUnavailable(string details)
    {
        ShowToast(
            "Permission Required",
            $"System timezone permission is unavailable: {details}");
    }

    public void ShowInfo(string title, string message)
    {
        ShowToast(title, message);
    }

    private void ShowToast(string title, string body)
    {
        try
        {
            EnsureRegistered();
            var builder = new AppNotificationBuilder()
                .AddText(SecurityElement.Escape(title) ?? title)
                .AddText(SecurityElement.Escape(body) ?? body);

            AppNotificationManager.Default.Show(builder.BuildNotification());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to display Windows App SDK notification: {Title}", title);
        }
    }
}
