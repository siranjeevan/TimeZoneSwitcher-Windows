namespace TimeZoneSwitcher.Core.Models;

/// <summary>
/// Represents a canonical IANA timezone with its CLDR Windows mapping,
/// geographic metadata, and current/historical offset capabilities.
/// </summary>
public sealed record TimeZoneItem
{
    public string IanaId { get; init; } = string.Empty;
    public string WindowsId { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;
    public string CountryFlag { get; init; } = "🌐";
    public string Region { get; init; } = string.Empty;
    public IReadOnlyList<string> Aliases { get; init; } = [];
    public string StandardName { get; init; } = string.Empty;
    public string DaylightName { get; init; } = string.Empty;
    public string StandardAbbreviation { get; init; } = string.Empty;
    public string DaylightAbbreviation { get; init; } = string.Empty;
    public bool SupportsDaylightSaving { get; init; }
    public TimeSpan BaseUtcOffset { get; init; }
    public TimeSpan CurrentUtcOffset { get; init; }
    public bool IsDaylightSavingNow { get; init; }
    public string CurrentAbbreviation => IsDaylightSavingNow ? DaylightAbbreviation : StandardAbbreviation;

    public string FormattedCurrentUtcOffset => FormatUtcOffset(CurrentUtcOffset);
    public string FormattedBaseUtcOffset => FormatUtcOffset(BaseUtcOffset);

    public string DisplayTitle => string.IsNullOrWhiteSpace(Country) || Country == Region
        ? City
        : $"{City}, {Country}";

    public static string FormatUtcOffset(TimeSpan offset)
    {
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        var abs = offset.Duration();
        return $"UTC{sign}{abs.Hours:D2}:{abs.Minutes:D2}";
    }
}

/// <summary>
/// Computed clock state for a timezone at a specific instant in time.
/// </summary>
public sealed record ClockSnapshot
{
    public required string IanaId { get; init; }
    public required DateTimeOffset LocalTime { get; init; }
    public required string FormattedTime { get; init; }
    public required string FormattedDate { get; init; }
    public required string FormattedUtcOffset { get; init; }
    public required string Abbreviation { get; init; }
    public required bool IsDaytime { get; init; }
    public required bool IsDaylightSaving { get; init; }
    public required bool SupportsDaylightSaving { get; init; }
}
