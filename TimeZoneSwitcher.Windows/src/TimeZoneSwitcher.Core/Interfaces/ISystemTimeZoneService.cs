using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Interfaces;

public interface ISystemTimeZoneService
{
    string GetCurrentWindowsTimeZoneId();
    string GetCurrentIanaTimeZoneId();
    bool HasDirectTimeZonePrivilege();
    Task<TimezoneSwitchResult> SwitchTimeZoneAsync(string ianaTimezoneId, CancellationToken cancellationToken = default);
}
