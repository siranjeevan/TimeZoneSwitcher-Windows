using Microsoft.Extensions.Logging.Abstractions;
using TimeZoneSwitcher.Core.Models;
using TimeZoneSwitcher.Core.Services;
using TimeZoneSwitcher.Infrastructure.Database;
using TimeZoneSwitcher.Infrastructure.Repositories;
using TimeZoneSwitcher.Infrastructure.Windows;
using Xunit;

namespace TimeZoneSwitcher.Integration.Tests;

public sealed class StorageAndSystemTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly SqliteDbContext _db;

    public StorageAndSystemTests()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"tzs_test_{Guid.NewGuid():N}.db");
        _db = new SqliteDbContext(_tempDbPath);
    }

    [Fact]
    public async Task FavoritesRepository_AddReorderRemove_PersistsCorrectly()
    {
        var migrator = new DatabaseMigrator(_db, NullLogger<DatabaseMigrator>.Instance);
        await migrator.InitializeAsync();

        var repo = new FavoritesRepository(_db);
        await repo.AddFavoriteAsync("Europe/London");
        await repo.AddFavoriteAsync("Asia/Tokyo");

        var list = await repo.GetFavoritesAsync();
        Assert.Contains(list, f => f.IanaTimezoneId == "Europe/London");
        Assert.Contains(list, f => f.IanaTimezoneId == "Asia/Tokyo");

        await repo.ReorderFavoritesAsync(["Asia/Tokyo", "Europe/London", "Asia/Kolkata", "America/Los_Angeles"]);
        var reordered = await repo.GetFavoritesAsync();
        Assert.Equal("Asia/Tokyo", reordered[0].IanaTimezoneId);

        await repo.RemoveFavoriteAsync("Europe/London");
        Assert.False(await repo.IsFavoriteAsync("Europe/London"));
    }

    [Fact]
    public async Task RecentTimezonesRepository_EnforcesMax20AndNewestFirst()
    {
        var migrator = new DatabaseMigrator(_db, NullLogger<DatabaseMigrator>.Instance);
        await migrator.InitializeAsync();

        var repo = new RecentTimezonesRepository(_db);
        for (int i = 0; i < 25; i++)
        {
            await repo.RecordUsageAsync($"Zone/City_{i:D2}");
        }

        var recents = await repo.GetRecentsAsync(20);
        Assert.Equal(20, recents.Count);
        Assert.Equal("Zone/City_24", recents[0].IanaTimezoneId);

        await repo.RemoveRecentAsync("Zone/City_24");
        var afterRemove = await repo.GetRecentsAsync(20);
        Assert.Equal(19, afterRemove.Count);

        await repo.ClearRecentsAsync();
        Assert.Empty(await repo.GetRecentsAsync(20));
    }

    [Fact]
    public async Task SettingsRepository_SaveExportImportReset_RoundTrips()
    {
        var migrator = new DatabaseMigrator(_db, NullLogger<DatabaseMigrator>.Instance);
        await migrator.InitializeAsync();

        var repo = new SettingsRepository(_db);
        var custom = new AppSettingsData
        {
            Theme = AppThemeMode.Dark,
            Use24HourFormat = true,
            ConfirmBeforeSwitching = true
        };
        await repo.SaveSettingsAsync(custom);

        var loaded = await repo.GetSettingsAsync();
        Assert.Equal(AppThemeMode.Dark, loaded.Theme);
        Assert.True(loaded.Use24HourFormat);
        Assert.True(loaded.ConfirmBeforeSwitching);

        var json = await repo.ExportSettingsJsonAsync();
        await repo.ResetSettingsAsync();
        var reset = await repo.GetSettingsAsync();
        Assert.Equal(AppThemeMode.System, reset.Theme);

        await repo.ImportSettingsJsonAsync(json);
        var imported = await repo.GetSettingsAsync();
        Assert.Equal(AppThemeMode.Dark, imported.Theme);
    }

    [Fact]
    public async Task SystemTimeZoneService_ReadsCurrentSystemTimezone_AndRejectsInvalidTarget()
    {
        var catalog = new TimeZoneCatalogService();
        var sysTz = new SystemTimeZoneService(catalog, NullLogger<SystemTimeZoneService>.Instance);

        var currentWin = sysTz.GetCurrentWindowsTimeZoneId();
        var currentIana = sysTz.GetCurrentIanaTimeZoneId();
        Assert.False(string.IsNullOrWhiteSpace(currentWin));
        Assert.False(string.IsNullOrWhiteSpace(currentIana));

        // Safe negative test: never mutates the host system timezone during automated tests
        var invalidResult = await sysTz.SwitchTimeZoneAsync("Invalid/NonExistent_Zone");
        Assert.False(invalidResult.Success);
        Assert.Equal("UNMAPPED_TIMEZONE", invalidResult.ErrorCode);
    }

    public void Dispose()
    {
        try
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(_tempDbPath))
                File.Delete(_tempDbPath);
        }
        catch { }
    }
}
