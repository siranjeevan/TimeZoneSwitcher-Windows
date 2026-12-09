using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Interfaces;

public interface ITimeZoneConversionService
{
    ClockSnapshot GetSnapshot(TimeZoneItem item, DateTimeOffset utcNow, bool use24HourFormat, bool showSeconds);
    DateTimeOffset Convert(DateTimeOffset sourceTime, string targetIanaId);
    TimeSpan GetUtcOffsetAt(string ianaId, DateTimeOffset instant);
    bool IsDaylightSavingTimeAt(string ianaId, DateTimeOffset instant);
    string GetAbbreviationAt(string ianaId, DateTimeOffset instant);
    DateTimeOffset? GetNextDstTransition(string ianaId, DateTimeOffset fromUtc);
}
