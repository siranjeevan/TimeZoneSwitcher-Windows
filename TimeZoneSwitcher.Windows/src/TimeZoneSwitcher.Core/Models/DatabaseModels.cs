namespace TimeZoneSwitcher.Core.Models;

public sealed class TimezoneFavorite
{
    public long Id { get; set; }
    public required string IanaTimezoneId { get; set; }
    public int DisplayOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class RecentTimezone
{
    public long Id { get; set; }
    public required string IanaTimezoneId { get; set; }
    public DateTimeOffset LastUsedAt { get; set; }
}

public sealed class AppSetting
{
    public required string Key { get; set; }
    public required string Value { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class PinnedTimezone
{
    public long Id { get; set; }
    public required string IanaTimezoneId { get; set; }
    public int DisplayOrder { get; set; }
}
