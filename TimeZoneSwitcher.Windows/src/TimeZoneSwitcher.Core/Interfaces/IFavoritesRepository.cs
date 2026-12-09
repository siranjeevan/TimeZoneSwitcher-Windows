using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Interfaces;

public interface IFavoritesRepository
{
    Task<IReadOnlyList<TimezoneFavorite>> GetFavoritesAsync(CancellationToken ct = default);
    Task AddFavoriteAsync(string ianaTimezoneId, CancellationToken ct = default);
    Task RemoveFavoriteAsync(string ianaTimezoneId, CancellationToken ct = default);
    Task ReorderFavoritesAsync(IReadOnlyList<string> orderedIanaIds, CancellationToken ct = default);
    Task<bool> IsFavoriteAsync(string ianaTimezoneId, CancellationToken ct = default);

    Task<IReadOnlyList<PinnedTimezone>> GetPinnedAsync(CancellationToken ct = default);
    Task PinAsync(string ianaTimezoneId, CancellationToken ct = default);
    Task UnpinAsync(string ianaTimezoneId, CancellationToken ct = default);
    Task ReorderPinnedAsync(IReadOnlyList<string> orderedIanaIds, CancellationToken ct = default);
}
