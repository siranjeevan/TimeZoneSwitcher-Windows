using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Interfaces;

public interface ITimeZoneCatalogService
{
    IReadOnlyList<TimeZoneItem> GetAllTimeZones();
    IReadOnlyList<string> GetRegions();
    IReadOnlyList<TimeZoneItem> GetByRegion(string region);
    IReadOnlyList<TimeZoneItem> GetPopularTimeZones();
    TimeZoneItem? FindByIanaId(string ianaId);
    TimeZoneItem? FindByWindowsId(string windowsId);
    string? ResolveToWindowsId(string ianaId);
    string? ResolveToIanaId(string windowsId);
}
