using TimeZoneSwitcher.ElevatedHelper.Authorization;
using TimeZoneSwitcher.ElevatedHelper.IPC;
using TimeZoneSwitcher.ElevatedHelper.Timezone;

string? windowsTzId = null;
string? pipeName = null;

for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--windows-tz-id")
        windowsTzId = args[i + 1];
    else if (args[i] == "--pipe")
        pipeName = args[i + 1];
}

if (!InputValidator.IsValidPipeName(pipeName))
{
    Console.Error.WriteLine("Invalid or missing IPC pipe name.");
    return 2;
}

if (!InputValidator.IsValidWindowsTimeZoneId(windowsTzId))
{
    await PipeResponseWriter.SendAsync(pipeName!, new SwitchResponse(false, "INVALID_TZ_ID", "Invalid Windows timezone identifier.", null));
    return 3;
}

if (!PrivilegeManager.TryEnableTimeZonePrivilege(out var privErr))
{
    await PipeResponseWriter.SendAsync(pipeName!, new SwitchResponse(false, "PRIVILEGE_ERROR", $"Could not enable SeTimeZonePrivilege (Win32 error {privErr}).", null));
    return 4;
}

var (success, verified, errorCode, errorMessage) = ElevatedTimeZoneSetter.SetTimeZone(windowsTzId!);
await PipeResponseWriter.SendAsync(pipeName!, new SwitchResponse(success, errorCode, errorMessage, verified));

return success ? 0 : 1;
