using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using TimeZoneSwitcher.Core.Interfaces;

namespace TimeZoneSwitcher.Infrastructure.Windows;

public sealed class WindowsStartupService : IStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppValueName = "TimeZoneSwitcher";
    private readonly ILogger<WindowsStartupService> _logger;

    public WindowsStartupService(ILogger<WindowsStartupService> logger)
    {
        _logger = logger;
    }

    public Task<bool> IsStartupEnabledAsync()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var val = key?.GetValue(AppValueName) as string;
            return Task.FromResult(!string.IsNullOrWhiteSpace(val));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to read Windows startup registry key.");
            return Task.FromResult(false);
        }
    }

    public Task SetStartupEnabledAsync(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

            if (enabled)
            {
                var exePath = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exePath))
                    key.SetValue(AppValueName, $"\"{exePath}\" --minimized", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(AppValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update Windows startup registry key.");
        }

        return Task.CompletedTask;
    }
}
