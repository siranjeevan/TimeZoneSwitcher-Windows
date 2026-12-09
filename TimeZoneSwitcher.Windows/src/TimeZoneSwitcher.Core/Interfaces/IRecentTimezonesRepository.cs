using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Interfaces;

public interface IRecentTimezonesRepository
{
    Task<IReadOnlyList<RecentTimezone>> GetRecentsAsync(int limit = 20, CancellationToken ct = default);
    Task RecordUsageAsync(string ianaTimezoneId, CancellationToken ct = default);
    Task RemoveRecentAsync(string ianaTimezoneId, CancellationToken ct = default);
    Task ClearRecentsAsync(CancellationToken ct = default);
}
