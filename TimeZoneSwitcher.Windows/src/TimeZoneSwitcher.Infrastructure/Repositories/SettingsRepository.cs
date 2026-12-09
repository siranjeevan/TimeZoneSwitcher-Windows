using System.Text.Json;
using Microsoft.Data.Sqlite;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using TimeZoneSwitcher.Infrastructure.Database;

namespace TimeZoneSwitcher.Infrastructure.Repositories;

public sealed class SettingsRepository : ISettingsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly SqliteDbContext _db;

    public SettingsRepository(SqliteDbContext db)
    {
        _db = db;
    }

    public async Task<AppSettingsData> GetSettingsAsync(CancellationToken ct = default)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Key, Value FROM ApplicationSettings;";

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            dict[reader.GetString(0)] = reader.GetString(1);
        }

        var defaults = new AppSettingsData();
        return new AppSettingsData
        {
            Theme = dict.TryGetValue(nameof(AppSettingsData.Theme), out var theme) && Enum.TryParse<AppThemeMode>(theme, true, out var parsedTheme) ? parsedTheme : defaults.Theme,
            AccentColor = dict.GetValueOrDefault(nameof(AppSettingsData.AccentColor), defaults.AccentColor),
            Use24HourFormat = GetBool(dict, nameof(AppSettingsData.Use24HourFormat), defaults.Use24HourFormat),
            ShowSeconds = GetBool(dict, nameof(AppSettingsData.ShowSeconds), defaults.ShowSeconds),
            ShowDate = GetBool(dict, nameof(AppSettingsData.ShowDate), defaults.ShowDate),
            ShowUtcOffset = GetBool(dict, nameof(AppSettingsData.ShowUtcOffset), defaults.ShowUtcOffset),
            LaunchAtStartup = GetBool(dict, nameof(AppSettingsData.LaunchAtStartup), defaults.LaunchAtStartup),
            MinimizeToTray = GetBool(dict, nameof(AppSettingsData.MinimizeToTray), defaults.MinimizeToTray),
            CloseToTray = GetBool(dict, nameof(AppSettingsData.CloseToTray), defaults.CloseToTray),
            StartMinimized = GetBool(dict, nameof(AppSettingsData.StartMinimized), defaults.StartMinimized),
            ShowNotifications = GetBool(dict, nameof(AppSettingsData.ShowNotifications), defaults.ShowNotifications),
            ConfirmBeforeSwitching = GetBool(dict, nameof(AppSettingsData.ConfirmBeforeSwitching), defaults.ConfirmBeforeSwitching),
            ShowDaylightSavingInfo = GetBool(dict, nameof(AppSettingsData.ShowDaylightSavingInfo), defaults.ShowDaylightSavingInfo),
            ShowTimezoneIdentifiers = GetBool(dict, nameof(AppSettingsData.ShowTimezoneIdentifiers), defaults.ShowTimezoneIdentifiers),
            ShowTaskbarClockBar = GetBool(dict, nameof(AppSettingsData.ShowTaskbarClockBar), defaults.ShowTaskbarClockBar),
            HideActiveFromTaskbarBar = GetBool(dict, nameof(AppSettingsData.HideActiveFromTaskbarBar), defaults.HideActiveFromTaskbarBar)
        };
    }

    public async Task SaveSettingsAsync(AppSettingsData settings, CancellationToken ct = default)
    {
        var pairs = new Dictionary<string, string>
        {
            [nameof(AppSettingsData.Theme)] = settings.Theme.ToString(),
            [nameof(AppSettingsData.AccentColor)] = settings.AccentColor,
            [nameof(AppSettingsData.Use24HourFormat)] = settings.Use24HourFormat.ToString(),
            [nameof(AppSettingsData.ShowSeconds)] = settings.ShowSeconds.ToString(),
            [nameof(AppSettingsData.ShowDate)] = settings.ShowDate.ToString(),
            [nameof(AppSettingsData.ShowUtcOffset)] = settings.ShowUtcOffset.ToString(),
            [nameof(AppSettingsData.LaunchAtStartup)] = settings.LaunchAtStartup.ToString(),
            [nameof(AppSettingsData.MinimizeToTray)] = settings.MinimizeToTray.ToString(),
            [nameof(AppSettingsData.CloseToTray)] = settings.CloseToTray.ToString(),
            [nameof(AppSettingsData.StartMinimized)] = settings.StartMinimized.ToString(),
            [nameof(AppSettingsData.ShowNotifications)] = settings.ShowNotifications.ToString(),
            [nameof(AppSettingsData.ConfirmBeforeSwitching)] = settings.ConfirmBeforeSwitching.ToString(),
            [nameof(AppSettingsData.ShowDaylightSavingInfo)] = settings.ShowDaylightSavingInfo.ToString(),
            [nameof(AppSettingsData.ShowTimezoneIdentifiers)] = settings.ShowTimezoneIdentifiers.ToString(),
            [nameof(AppSettingsData.ShowTaskbarClockBar)] = settings.ShowTaskbarClockBar.ToString(),
            [nameof(AppSettingsData.HideActiveFromTaskbarBar)] = settings.HideActiveFromTaskbarBar.ToString()
        };

        var now = DateTimeOffset.UtcNow.ToString("O");
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct).ConfigureAwait(false);

        foreach (var (key, value) in pairs)
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO ApplicationSettings (Key, Value, UpdatedAt)
                VALUES (@key, @value, @now)
                ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value, UpdatedAt = excluded.UpdatedAt;
                """;
            cmd.Parameters.AddWithValue("@key", key);
            cmd.Parameters.AddWithValue("@value", value);
            cmd.Parameters.AddWithValue("@now", now);
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        await tx.CommitAsync(ct).ConfigureAwait(false);
    }

    public async Task ResetSettingsAsync(CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ApplicationSettings;";
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);

        await SaveSettingsAsync(new AppSettingsData(), ct).ConfigureAwait(false);
    }

    public async Task<string> ExportSettingsJsonAsync(CancellationToken ct = default)
    {
        var current = await GetSettingsAsync(ct).ConfigureAwait(false);
        return JsonSerializer.Serialize(current, JsonOptions);
    }

    public async Task ImportSettingsJsonAsync(string json, CancellationToken ct = default)
    {
        var parsed = JsonSerializer.Deserialize<AppSettingsData>(json, JsonOptions)
            ?? throw new InvalidDataException("Settings JSON is empty or invalid.");

        await SaveSettingsAsync(parsed, ct).ConfigureAwait(false);
    }

    private static bool GetBool(Dictionary<string, string> dict, string key, bool fallback) =>
        dict.TryGetValue(key, out var raw) && bool.TryParse(raw, out var val) ? val : fallback;
}
