using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Infrastructure.Windows;

public sealed class SystemTimeZoneService : ISystemTimeZoneService
{
    private readonly ITimeZoneCatalogService _catalog;
    private readonly ILogger<SystemTimeZoneService> _logger;

    public SystemTimeZoneService(ITimeZoneCatalogService catalog, ILogger<SystemTimeZoneService> logger)
    {
        _catalog = catalog;
        _logger = logger;
    }

    public string GetCurrentWindowsTimeZoneId()
    {
        var result = NativeTimeZoneApi.GetDynamicTimeZoneInformation(out var dtzi);
        if (result != uint.MaxValue && !string.IsNullOrWhiteSpace(dtzi.TimeZoneKeyName))
            return dtzi.TimeZoneKeyName;

        TimeZoneInfo.ClearCachedData();
        return TimeZoneInfo.Local.Id;
    }

    public string GetCurrentIanaTimeZoneId()
    {
        var winId = GetCurrentWindowsTimeZoneId();
        return _catalog.ResolveToIanaId(winId) ?? "UTC";
    }

    public bool HasDirectTimeZonePrivilege() =>
        WindowsPrivilegeChecker.TryEnableTimeZonePrivilege(out _);

    public async Task<TimezoneSwitchResult> SwitchTimeZoneAsync(string ianaTimezoneId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ianaTimezoneId))
            return TimezoneSwitchResult.Failed(ianaTimezoneId, "INVALID_INPUT", "Timezone identifier cannot be empty.");

        var windowsId = _catalog.ResolveToWindowsId(ianaTimezoneId);
        if (string.IsNullOrWhiteSpace(windowsId))
            return TimezoneSwitchResult.Failed(ianaTimezoneId, "UNMAPPED_TIMEZONE", $"Unable to map '{ianaTimezoneId}' to a Windows timezone.");

        if (!NativeTimeZoneApi.TryFindDynamicTimeZone(windowsId, out var dtzi))
            return TimezoneSwitchResult.Failed(ianaTimezoneId, "UNKNOWN_WINDOWS_TZ", $"Windows timezone '{windowsId}' is not available on this system.");

        // 1. Try direct in-process switch if the current user already holds SeTimeZonePrivilege
        if (WindowsPrivilegeChecker.TryEnableTimeZonePrivilege(out _))
        {
            if (NativeTimeZoneApi.SetDynamicTimeZoneInformation(in dtzi))
            {
                NativeTimeZoneApi.BroadcastTimeZoneChange();
                TimeZoneInfo.ClearCachedData();

                var verified = GetCurrentWindowsTimeZoneId();
                if (string.Equals(verified, windowsId, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("Switched system timezone directly to {WindowsId} ({IanaId}).", windowsId, ianaTimezoneId);
                    return TimezoneSwitchResult.Succeeded(ianaTimezoneId, windowsId, verified);
                }
            }
            else
            {
                var err = Marshal.GetLastWin32Error();
                _logger.LogWarning("Direct SetDynamicTimeZoneInformation failed with Win32 error {Error}. Falling back to elevated helper.", err);
            }
        }

        // 2. Fallback to narrowly-scoped elevated helper via UAC + Named Pipe IPC
        return await SwitchViaElevatedHelperAsync(ianaTimezoneId, windowsId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<TimezoneSwitchResult> SwitchViaElevatedHelperAsync(string ianaTimezoneId, string windowsId, CancellationToken ct)
    {
        var helperPath = LocateElevatedHelper();
        if (helperPath is null)
        {
            return TimezoneSwitchResult.Failed(
                ianaTimezoneId,
                "HELPER_NOT_FOUND",
                "TimeZoneSwitcher.ElevatedHelper.exe could not be found next to the application executable.",
                permissionUnavailable: true);
        }

        var pipeName = $"TimeZoneSwitcher_IPC_{Guid.NewGuid():N}";
        using var pipeServer = new NamedPipeServerStream(
            pipeName,
            PipeDirection.In,
            1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);

        var startInfo = new ProcessStartInfo
        {
            FileName = helperPath,
            UseShellExecute = true,
            Verb = "runas",
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        startInfo.ArgumentList.Add("--windows-tz-id");
        startInfo.ArgumentList.Add(windowsId);
        startInfo.ArgumentList.Add("--pipe");
        startInfo.ArgumentList.Add(pipeName);

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == NativeTimeZoneApi.ERROR_CANCELLED)
        {
            _logger.LogInformation("User cancelled UAC elevation for timezone switch to {IanaId}.", ianaTimezoneId);
            return TimezoneSwitchResult.Cancelled(ianaTimezoneId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to launch elevated helper.");
            return TimezoneSwitchResult.Failed(ianaTimezoneId, "ELEVATION_FAILED", ex.Message, permissionUnavailable: true);
        }

        if (process is null)
            return TimezoneSwitchResult.Failed(ianaTimezoneId, "ELEVATION_FAILED", "Could not start the elevated helper process.");

        using (process)
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));

            try
            {
                await pipeServer.WaitForConnectionAsync(timeoutCts.Token).ConfigureAwait(false);
                using var reader = new StreamReader(pipeServer);
                var json = await reader.ReadToEndAsync(timeoutCts.Token).ConfigureAwait(false);
                await process.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);

                var response = JsonSerializer.Deserialize<ElevatedSwitchResponse>(json);
                if (response is null || !response.Success)
                {
                    return TimezoneSwitchResult.Failed(
                        ianaTimezoneId,
                        response?.ErrorCode ?? "HELPER_ERROR",
                        response?.ErrorMessage ?? "Elevated helper failed to switch timezone.");
                }

                TimeZoneInfo.ClearCachedData();
                var verified = GetCurrentWindowsTimeZoneId();
                if (!string.Equals(verified, windowsId, StringComparison.OrdinalIgnoreCase))
                {
                    return TimezoneSwitchResult.Failed(
                        ianaTimezoneId,
                        "VERIFICATION_FAILED",
                        $"Expected '{windowsId}', but system reported '{verified}'.");
                }

                _logger.LogInformation("Switched system timezone via elevated helper to {WindowsId} ({IanaId}).", windowsId, ianaTimezoneId);
                return TimezoneSwitchResult.Succeeded(ianaTimezoneId, windowsId, verified);
            }
            catch (OperationCanceledException)
            {
                return TimezoneSwitchResult.Failed(ianaTimezoneId, "IPC_TIMEOUT", "Timed out waiting for elevated helper response.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error communicating with elevated helper.");
                return TimezoneSwitchResult.Failed(ianaTimezoneId, "IPC_ERROR", ex.Message);
            }
        }
    }

    private static string? LocateElevatedHelper()
    {
        var baseDir = AppContext.BaseDirectory;
        var candidate = Path.Combine(baseDir, "TimeZoneSwitcher.ElevatedHelper.exe");
        return File.Exists(candidate) ? candidate : null;
    }

    private sealed record ElevatedSwitchResponse(bool Success, string? ErrorCode, string? ErrorMessage, string? VerifiedWindowsId);
}
