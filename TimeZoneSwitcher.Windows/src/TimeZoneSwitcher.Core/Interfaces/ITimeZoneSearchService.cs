using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Interfaces;

public interface ITimeZoneSearchService
{
    IReadOnlyList<SearchResult> Search(string query, IReadOnlyList<TimeZoneItem> catalog, int maxResults = 50);
}
