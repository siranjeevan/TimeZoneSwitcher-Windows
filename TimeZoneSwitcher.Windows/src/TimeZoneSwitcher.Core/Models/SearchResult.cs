namespace TimeZoneSwitcher.Core.Models;

public sealed record SearchHighlight(int StartIndex, int Length);

public sealed record SearchResult
{
    public TimeZoneItem Item { get; init; } = new();
    public int Score { get; init; }
    public string MatchedField { get; init; } = string.Empty;
    public string MatchedText { get; init; } = string.Empty;
    public IReadOnlyList<SearchHighlight> Highlights { get; init; } = [];
}
