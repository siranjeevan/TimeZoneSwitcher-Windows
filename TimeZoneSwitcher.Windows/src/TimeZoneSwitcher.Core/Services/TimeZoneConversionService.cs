using System.Globalization;
using TimeZoneConverter;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Services;

public sealed class TimeZoneConversionService : ITimeZoneConversionService
{
    public ClockSnapshot GetSnapshot(TimeZoneItem item, DateTimeOffset utcNow, bool use24HourFormat, bool showSeconds)
    {
        var tzInfo = GetTimeZoneInfoSafe(item.IanaId, item.WindowsId);
        var localTime = TimeZoneInfo.ConvertTime(utcNow, tzInfo);
        var isDst = tzInfo.IsDaylightSavingTime(utcNow);
        var offset = tzInfo.GetUtcOffset(utcNow);

        var timePattern = (use24HourFormat, showSeconds) switch
        {
            (true, true) => "HH:mm:ss",
            (true, false) => "HH:mm",
            (false, true) => "h:mm:ss tt",
            (false, false) => "h:mm tt"
        };

        var abbr = isDst ? item.DaylightAbbreviation : item.StandardAbbreviation;
        var isDaytime = localTime.Hour is >= 6 and < 18;

        return new ClockSnapshot
        {
            IanaId = item.IanaId,
            LocalTime = localTime,
            FormattedTime = localTime.ToString(timePattern, CultureInfo.InvariantCulture),
            FormattedDate = localTime.ToString("ddd, MMM d", CultureInfo.InvariantCulture),
            FormattedUtcOffset = TimeZoneItem.FormatUtcOffset(offset),
            Abbreviation = abbr,
            IsDaytime = isDaytime,
            IsDaylightSaving = isDst,
            SupportsDaylightSaving = tzInfo.SupportsDaylightSavingTime
        };
    }

    public DateTimeOffset Convert(DateTimeOffset sourceTime, string targetIanaId)
    {
        var tzInfo = TZConvert.GetTimeZoneInfo(targetIanaId);
        return TimeZoneInfo.ConvertTime(sourceTime, tzInfo);
    }

    public TimeSpan GetUtcOffsetAt(string ianaId, DateTimeOffset instant)
    {
        var tzInfo = TZConvert.GetTimeZoneInfo(ianaId);
        return tzInfo.GetUtcOffset(instant);
    }

    public bool IsDaylightSavingTimeAt(string ianaId, DateTimeOffset instant)
    {
        var tzInfo = TZConvert.GetTimeZoneInfo(ianaId);
        return tzInfo.IsDaylightSavingTime(instant);
    }

    public string GetAbbreviationAt(string ianaId, DateTimeOffset instant)
    {
        var tzInfo = TZConvert.GetTimeZoneInfo(ianaId);
        var isDst = tzInfo.IsDaylightSavingTime(instant);
        var loc = Timezone.FriendlyLocationData.Resolve(ianaId);

        if (isDst && !string.IsNullOrEmpty(loc.DaylightAbbreviation))
            return loc.DaylightAbbreviation;
        if (!isDst && !string.IsNullOrEmpty(loc.StandardAbbreviation))
            return loc.StandardAbbreviation;

        var name = isDst ? tzInfo.DaylightName : tzInfo.StandardName;
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length >= 2)
        {
            var initials = string.Concat(words.Where(w => char.IsLetter(w[0])).Select(w => char.ToUpperInvariant(w[0])));
            if (initials.Length is >= 2 and <= 5)
                return initials;
        }

        return TimeZoneItem.FormatUtcOffset(tzInfo.GetUtcOffset(instant));
    }

    public DateTimeOffset? GetNextDstTransition(string ianaId, DateTimeOffset fromUtc)
    {
        var tzInfo = TZConvert.GetTimeZoneInfo(ianaId);
        if (!tzInfo.SupportsDaylightSavingTime)
            return null;

        var currentDst = tzInfo.IsDaylightSavingTime(fromUtc);
        var searchStart = fromUtc.ToUniversalTime();

        // Binary-refine day-by-day up to 370 days ahead to locate the exact transition hour/minute
        for (int day = 1; day <= 370; day++)
        {
            var probe = searchStart.AddDays(day);
            if (tzInfo.IsDaylightSavingTime(probe) != currentDst)
            {
                var low = searchStart.AddDays(day - 1);
                var high = probe;
                while ((high - low) > TimeSpan.FromMinutes(1))
                {
                    var mid = low + TimeSpan.FromTicks((high - low).Ticks / 2);
                    if (tzInfo.IsDaylightSavingTime(mid) == currentDst)
                        low = mid;
                    else
                        high = mid;
                }
                return high;
            }
        }

        return null;
    }

    private static TimeZoneInfo GetTimeZoneInfoSafe(string ianaId, string windowsId)
    {
        if (TZConvert.TryGetTimeZoneInfo(ianaId, out var tzInfo))
            return tzInfo;

        return TimeZoneInfo.FindSystemTimeZoneById(windowsId);
    }
}
