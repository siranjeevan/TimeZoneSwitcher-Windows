using TimeZoneConverter;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using TimeZoneSwitcher.Core.Timezone;

namespace TimeZoneSwitcher.Core.Services;

public sealed class TimeZoneCatalogService : ITimeZoneCatalogService
{
    private readonly List<TimeZoneItem> _catalog;
    private readonly Dictionary<string, TimeZoneItem> _byIanaId;
    private readonly Dictionary<string, TimeZoneItem> _byWindowsId;

    public TimeZoneCatalogService()
    {
        _catalog = BuildCatalog();
        _byIanaId = new Dictionary<string, TimeZoneItem>(StringComparer.OrdinalIgnoreCase);
        _byWindowsId = new Dictionary<string, TimeZoneItem>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in _catalog)
        {
            _byIanaId.TryAdd(item.IanaId, item);
            if (!string.IsNullOrEmpty(item.WindowsId))
            {
                _byWindowsId.TryAdd(item.WindowsId, item);
            }
        }
    }

    public IReadOnlyList<TimeZoneItem> GetAllTimeZones() => _catalog;

    public IReadOnlyList<string> GetRegions() => FriendlyLocationData.Regions;

    public IReadOnlyList<TimeZoneItem> GetByRegion(string region) =>
        _catalog.Where(t => string.Equals(t.Region, region, StringComparison.OrdinalIgnoreCase))
                .OrderBy(t => t.City, StringComparer.OrdinalIgnoreCase)
                .ToList();

    public IReadOnlyList<TimeZoneItem> GetPopularTimeZones()
    {
        var results = new List<TimeZoneItem>();
        foreach (var id in FriendlyLocationData.PopularIanaIds)
        {
            var found = FindByIanaId(id);
            if (found is not null)
                results.Add(found);
        }
        return results;
    }

    public TimeZoneItem? FindByIanaId(string ianaId)
    {
        if (string.IsNullOrWhiteSpace(ianaId))
            return null;

        if (_byIanaId.TryGetValue(ianaId, out var direct))
            return direct;

        // Handle legacy/linked IANA names (e.g. Asia/Calcutta -> Asia/Kolkata) via Windows mapping
        if (TZConvert.TryIanaToWindows(ianaId, out var windowsId) &&
            TZConvert.TryWindowsToIana(windowsId, out var canonicalIana) &&
            _byIanaId.TryGetValue(canonicalIana, out var viaWindows))
        {
            return viaWindows;
        }

        return null;
    }

    public TimeZoneItem? FindByWindowsId(string windowsId)
    {
        if (string.IsNullOrWhiteSpace(windowsId))
            return null;

        if (TZConvert.TryWindowsToIana(windowsId, out var ianaId) &&
            _byIanaId.TryGetValue(ianaId, out var exact))
        {
            return exact;
        }

        return _byWindowsId.TryGetValue(windowsId, out var fallback) ? fallback : null;
    }

    public string? ResolveToWindowsId(string ianaId)
    {
        if (string.IsNullOrWhiteSpace(ianaId))
            return null;

        return TZConvert.TryIanaToWindows(ianaId, out var windowsId) ? windowsId : null;
    }

    public string? ResolveToIanaId(string windowsId)
    {
        if (string.IsNullOrWhiteSpace(windowsId))
            return null;

        return TZConvert.TryWindowsToIana(windowsId, out var ianaId) ? ianaId : null;
    }

    private static List<TimeZoneItem> BuildCatalog()
    {
        var nowUtc = DateTimeOffset.UtcNow;
        var allowedRegions = new HashSet<string>(FriendlyLocationData.Regions, StringComparer.OrdinalIgnoreCase);
        var items = new List<TimeZoneItem>();

        foreach (var ianaId in TZConvert.KnownIanaTimeZoneNames)
        {
            if (!ianaId.Contains('/'))
                continue;

            var prefix = ianaId.Split('/')[0];
            var normalizedRegion = FriendlyLocationData.NormalizeRegion(prefix);
            if (!allowedRegions.Contains(normalizedRegion))
                continue;

            // Skip deprecated/duplicate links when a canonical name exists in the same region unless it's widely known
            if (string.Equals(ianaId, "Asia/Calcutta", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!TZConvert.TryIanaToWindows(ianaId, out var windowsId))
                continue;

            TimeZoneInfo tzInfo;
            try
            {
                tzInfo = TZConvert.GetTimeZoneInfo(ianaId);
            }
            catch
            {
                continue;
            }

            var loc = FriendlyLocationData.Resolve(ianaId);
            var currentOffset = tzInfo.GetUtcOffset(nowUtc);
            var isDst = tzInfo.IsDaylightSavingTime(nowUtc);
            var stdAbbr = loc.StandardAbbreviation ?? DeriveAbbreviation(tzInfo.StandardName, currentOffset);
            var dstAbbr = loc.DaylightAbbreviation ?? DeriveAbbreviation(tzInfo.DaylightName, tzInfo.BaseUtcOffset + TimeSpan.FromHours(1));

            items.Add(new TimeZoneItem
            {
                IanaId = ianaId,
                WindowsId = windowsId,
                City = loc.City,
                Country = loc.Country,
                CountryFlag = loc.Flag,
                Region = loc.Region,
                Aliases = loc.Aliases,
                StandardName = tzInfo.StandardName,
                DaylightName = tzInfo.DaylightName,
                StandardAbbreviation = stdAbbr,
                DaylightAbbreviation = dstAbbr,
                SupportsDaylightSaving = tzInfo.SupportsDaylightSavingTime,
                BaseUtcOffset = tzInfo.BaseUtcOffset,
                CurrentUtcOffset = currentOffset,
                IsDaylightSavingNow = isDst
            });
        }

        return items
            .OrderBy(t => t.City, StringComparer.OrdinalIgnoreCase)
            .ThenBy(t => t.IanaId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string DeriveAbbreviation(string fullName, TimeSpan offset)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return TimeZoneItem.FormatUtcOffset(offset);

        var words = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length >= 2)
        {
            var initials = string.Concat(words.Where(w => char.IsLetter(w[0])).Select(w => char.ToUpperInvariant(w[0])));
            if (initials.Length is >= 2 and <= 5)
                return initials;
        }

        return TimeZoneItem.FormatUtcOffset(offset);
    }
}
