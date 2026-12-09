using TimeZoneSwitcher.Core.Services;
using Xunit;

namespace TimeZoneSwitcher.Timezone.Tests;

public sealed class DaylightSavingTests
{
    private readonly TimeZoneCatalogService _catalog = new();
    private readonly TimeZoneConversionService _conversion = new();

    [Theory]
    [InlineData("America/Los_Angeles", "Pacific Standard Time")]
    [InlineData("America/New_York", "Eastern Standard Time")]
    [InlineData("America/Chicago", "Central Standard Time")]
    [InlineData("Europe/London", "GMT Standard Time")]
    [InlineData("Asia/Kolkata", "India Standard Time")]
    [InlineData("Asia/Tokyo", "Tokyo Standard Time")]
    [InlineData("Australia/Sydney", "AUS Eastern Standard Time")]
    public void Catalog_MapsCanonicalIanaToWindows(string ianaId, string expectedWindowsId)
    {
        var item = _catalog.FindByIanaId(ianaId);
        Assert.NotNull(item);
        Assert.Equal(expectedWindowsId, item.WindowsId);
    }

    [Fact]
    public void PacificTime_DistinguishesPstAndPdtAcrossSeasons()
    {
        var winterUtc = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var summerUtc = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);

        Assert.False(_conversion.IsDaylightSavingTimeAt("America/Los_Angeles", winterUtc));
        Assert.Equal(TimeSpan.FromHours(-8), _conversion.GetUtcOffsetAt("America/Los_Angeles", winterUtc));
        Assert.Equal("PST", _conversion.GetAbbreviationAt("America/Los_Angeles", winterUtc));

        Assert.True(_conversion.IsDaylightSavingTimeAt("America/Los_Angeles", summerUtc));
        Assert.Equal(TimeSpan.FromHours(-7), _conversion.GetUtcOffsetAt("America/Los_Angeles", summerUtc));
        Assert.Equal("PDT", _conversion.GetAbbreviationAt("America/Los_Angeles", summerUtc));
    }

    [Fact]
    public void EasternTime_DistinguishesEstAndEdtAcrossSeasons()
    {
        var winterUtc = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var summerUtc = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal("EST", _conversion.GetAbbreviationAt("America/New_York", winterUtc));
        Assert.Equal(TimeSpan.FromHours(-5), _conversion.GetUtcOffsetAt("America/New_York", winterUtc));

        Assert.Equal("EDT", _conversion.GetAbbreviationAt("America/New_York", summerUtc));
        Assert.Equal(TimeSpan.FromHours(-4), _conversion.GetUtcOffsetAt("America/New_York", summerUtc));
    }

    [Theory]
    [InlineData("Asia/Kolkata", 5.5)]
    [InlineData("Asia/Tokyo", 9.0)]
    [InlineData("America/Phoenix", -7.0)]
    public void NonDstRegions_MaintainConstantOffsetYearRound(string ianaId, double expectedHours)
    {
        var winterUtc = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var summerUtc = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);

        Assert.False(_conversion.IsDaylightSavingTimeAt(ianaId, winterUtc));
        Assert.False(_conversion.IsDaylightSavingTimeAt(ianaId, summerUtc));
        Assert.Equal(TimeSpan.FromHours(expectedHours), _conversion.GetUtcOffsetAt(ianaId, winterUtc));
        Assert.Equal(TimeSpan.FromHours(expectedHours), _conversion.GetUtcOffsetAt(ianaId, summerUtc));
    }

    [Fact]
    public void DstBoundaryDates_And_FutureHistoricalConversions_WorkCorrectly()
    {
        // 2026-03-08 US DST spring-forward: 09:59 UTC is 01:59 PST (-8), 10:01 UTC is 03:01 PDT (-7)
        var beforeSpring = new DateTimeOffset(2026, 3, 8, 9, 59, 0, TimeSpan.Zero);
        var afterSpring = new DateTimeOffset(2026, 3, 8, 10, 1, 0, TimeSpan.Zero);

        Assert.False(_conversion.IsDaylightSavingTimeAt("America/Los_Angeles", beforeSpring));
        Assert.True(_conversion.IsDaylightSavingTimeAt("America/Los_Angeles", afterSpring));

        // Historical & future dates
        var historical = new DateTimeOffset(2015, 7, 1, 12, 0, 0, TimeSpan.Zero);
        var future = new DateTimeOffset(2030, 7, 1, 12, 0, 0, TimeSpan.Zero);
        Assert.True(_conversion.IsDaylightSavingTimeAt("Europe/London", historical));
        Assert.True(_conversion.IsDaylightSavingTimeAt("Europe/London", future));

        var nextTransition = _conversion.GetNextDstTransition("America/Los_Angeles", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        Assert.NotNull(nextTransition);
    }
}
