using TimeZoneSwitcher.Core.Services;
using Xunit;

namespace TimeZoneSwitcher.Core.Tests;

public sealed class SearchServiceTests
{
    private readonly TimeZoneCatalogService _catalog = new();
    private readonly TimeZoneSearchService _search = new();

    [Theory]
    [InlineData("Los Angeles", "America/Los_Angeles")]
    [InlineData("New York", "America/New_York")]
    [InlineData("London", "Europe/London")]
    [InlineData("Tokyo", "Asia/Tokyo")]
    [InlineData("Kolkata", "Asia/Kolkata")]
    public void Search_ExactCity_ReturnsExpectedFirstResult(string query, string expectedIanaId)
    {
        var results = _search.Search(query, _catalog.GetAllTimeZones());
        Assert.NotEmpty(results);
        Assert.Equal(expectedIanaId, results[0].Item.IanaId);
    }

    [Theory]
    [InlineData("India", "Asia/Kolkata")]
    [InlineData("Japan", "Asia/Tokyo")]
    [InlineData("United Kingdom", "Europe/London")]
    public void Search_Country_FindsMatchingZones(string query, string expectedIanaId)
    {
        var results = _search.Search(query, _catalog.GetAllTimeZones());
        Assert.Contains(results, r => r.Item.IanaId == expectedIanaId);
    }

    [Theory]
    [InlineData("America/Los_Angeles")]
    [InlineData("America/New_York")]
    [InlineData("Asia/Kolkata")]
    [InlineData("Australia/Sydney")]
    public void Search_IanaIdentifier_ExactMatchFirst(string ianaId)
    {
        var results = _search.Search(ianaId, _catalog.GetAllTimeZones());
        Assert.NotEmpty(results);
        Assert.Equal(ianaId, results[0].Item.IanaId);
    }

    [Theory]
    [InlineData("PST", "America/Los_Angeles")]
    [InlineData("Pacific Time", "America/Los_Angeles")]
    [InlineData("Bharat", "Asia/Kolkata")]
    [InlineData("IST", "Asia/Kolkata")]
    public void Search_AliasAndAbbreviation_FindsExpectedZone(string query, string expectedIanaId)
    {
        var results = _search.Search(query, _catalog.GetAllTimeZones());
        Assert.Contains(results, r => r.Item.IanaId == expectedIanaId);
    }

    [Theory]
    [InlineData("+05:30", "Asia/Kolkata")]
    [InlineData("UTC+09:00", "Asia/Tokyo")]
    public void Search_UtcOffset_FindsMatchingZones(string offsetQuery, string expectedIanaId)
    {
        var results = _search.Search(offsetQuery, _catalog.GetAllTimeZones());
        Assert.Contains(results, r => r.Item.IanaId == expectedIanaId);
    }

    [Theory]
    [InlineData("Toky", "Asia/Tokyo")]
    [InlineData("Kolkta", "Asia/Kolkata")]
    [InlineData("Sydny", "Australia/Sydney")]
    public void Search_FuzzyQuery_FindsCloseMatch(string fuzzyQuery, string expectedIanaId)
    {
        var results = _search.Search(fuzzyQuery, _catalog.GetAllTimeZones());
        Assert.Contains(results, r => r.Item.IanaId == expectedIanaId);
    }

    [Fact]
    public void Catalog_OrganizesAllNineRegions()
    {
        var regions = _catalog.GetRegions();
        Assert.Equal(9, regions.Count);
        foreach (var region in regions)
        {
            Assert.NotEmpty(_catalog.GetByRegion(region));
        }
    }
}
