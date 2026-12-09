using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;

namespace TimeZoneSwitcher.Core.Services;

public sealed class TimeZoneSearchService : ITimeZoneSearchService
{
    public IReadOnlyList<SearchResult> Search(string query, IReadOnlyList<TimeZoneItem> catalog, int maxResults = 50)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return catalog.Take(maxResults)
                .Select(item => new SearchResult
                {
                    Item = item,
                    Score = 10,
                    MatchedField = "City",
                    MatchedText = item.City
                })
                .ToList();
        }

        var normalized = query.Trim();
        var results = new List<SearchResult>();

        foreach (var item in catalog)
        {
            var best = EvaluateMatch(normalized, item);
            if (best is not null)
                results.Add(best);
        }

        return results
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.Item.City, StringComparer.OrdinalIgnoreCase)
            .Take(maxResults)
            .ToList();
    }

    private static SearchResult? EvaluateMatch(string query, TimeZoneItem item)
    {
        var bestScore = 0;
        var matchedField = string.Empty;
        var matchedText = string.Empty;
        IReadOnlyList<SearchHighlight> highlights = [];

        void Consider(string field, string value, int exactScore, int prefixScore, int containsScore)
        {
            if (string.IsNullOrEmpty(value))
                return;

            if (string.Equals(value, query, StringComparison.OrdinalIgnoreCase))
            {
                if (exactScore > bestScore)
                {
                    bestScore = exactScore;
                    matchedField = field;
                    matchedText = value;
                    highlights = [new SearchHighlight(0, value.Length)];
                }
                return;
            }

            if (value.StartsWith(query, StringComparison.OrdinalIgnoreCase))
            {
                if (prefixScore > bestScore)
                {
                    bestScore = prefixScore;
                    matchedField = field;
                    matchedText = value;
                    highlights = [new SearchHighlight(0, query.Length)];
                }
                return;
            }

            var idx = value.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0 && containsScore > bestScore)
            {
                bestScore = containsScore;
                matchedField = field;
                matchedText = value;
                highlights = [new SearchHighlight(idx, query.Length)];
            }
        }

        // Exact & structured fields
        Consider("City", item.City, 1000, 850, 650);
        Consider("IanaId", item.IanaId, 980, 820, 620);
        Consider("Country", item.Country, 900, 780, 600);
        Consider("Abbreviation", item.CurrentAbbreviation, 880, 740, 520);
        Consider("StandardAbbreviation", item.StandardAbbreviation, 860, 720, 500);
        Consider("DaylightAbbreviation", item.DaylightAbbreviation, 860, 720, 500);
        Consider("WindowsId", item.WindowsId, 840, 700, 540);
        Consider("UtcOffset", item.FormattedCurrentUtcOffset, 830, 710, 560);
        Consider("Region", item.Region, 700, 600, 450);

        foreach (var alias in item.Aliases)
        {
            Consider("Alias", alias, 890, 760, 580);
        }

        // Support shorthand UTC/GMT offset queries like "-8", "+5:30", "GMT-08:00"
        if (bestScore == 0 && TryMatchOffsetQuery(query, item.FormattedCurrentUtcOffset))
        {
            bestScore = 750;
            matchedField = "UtcOffset";
            matchedText = item.FormattedCurrentUtcOffset;
        }

        // Fuzzy subsequence match for typos / abbreviations (e.g. "ls angeles", "toky", "kolkta")
        if (bestScore == 0 && query.Length >= 3)
        {
            var fuzzyScore = ComputeFuzzyScore(query, item.City);
            if (fuzzyScore > 0)
            {
                bestScore = fuzzyScore;
                matchedField = "City (Fuzzy)";
                matchedText = item.City;
            }
            else
            {
                var countryFuzzy = ComputeFuzzyScore(query, item.Country);
                if (countryFuzzy > 0)
                {
                    bestScore = countryFuzzy - 20;
                    matchedField = "Country (Fuzzy)";
                    matchedText = item.Country;
                }
            }
        }

        if (bestScore <= 0)
            return null;

        return new SearchResult
        {
            Item = item,
            Score = bestScore,
            MatchedField = matchedField,
            MatchedText = matchedText,
            Highlights = highlights
        };
    }

    private static bool TryMatchOffsetQuery(string query, string formattedUtcOffset)
    {
        var q = query.Replace("GMT", "UTC", StringComparison.OrdinalIgnoreCase).Trim();
        if (formattedUtcOffset.Contains(q, StringComparison.OrdinalIgnoreCase))
            return true;

        // Match "+5:30" against "UTC+05:30" or "-8" against "UTC-08:00"
        if (q.StartsWith('+') || q.StartsWith('-'))
        {
            var sign = q[0];
            var rest = q[1..];
            if (int.TryParse(rest, out var wholeHours))
            {
                var normalized = $"UTC{sign}{wholeHours:D2}:00";
                return string.Equals(formattedUtcOffset, normalized, StringComparison.OrdinalIgnoreCase);
            }

            var parts = rest.Split(':');
            if (parts.Length == 2 && int.TryParse(parts[0], out var h) && int.TryParse(parts[1], out var m))
            {
                var normalized = $"UTC{sign}{h:D2}:{m:D2}";
                return string.Equals(formattedUtcOffset, normalized, StringComparison.OrdinalIgnoreCase);
            }
        }

        return false;
    }

    private static int ComputeFuzzyScore(string query, string target)
    {
        if (string.IsNullOrEmpty(target) || query.Length > target.Length + 2)
            return 0;

        // Subsequence match + edit distance check
        var dist = LevenshteinDistance(query.ToLowerInvariant(), target.ToLowerInvariant());
        var maxAllowed = query.Length <= 4 ? 1 : 2;
        if (dist <= maxAllowed)
            return 400 - (dist * 80);

        // Check ordered subsequence match
        int qi = 0;
        for (int ti = 0; ti < target.Length && qi < query.Length; ti++)
        {
            if (char.ToLowerInvariant(target[ti]) == char.ToLowerInvariant(query[qi]))
                qi++;
        }

        return qi == query.Length ? 250 : 0;
    }

    private static int LevenshteinDistance(string a, string b)
    {
        var dp = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) dp[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) dp[0, j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                dp[i, j] = Math.Min(
                    Math.Min(dp[i - 1, j] + 1, dp[i, j - 1] + 1),
                    dp[i - 1, j - 1] + cost);
            }
        }

        return dp[a.Length, b.Length];
    }
}
