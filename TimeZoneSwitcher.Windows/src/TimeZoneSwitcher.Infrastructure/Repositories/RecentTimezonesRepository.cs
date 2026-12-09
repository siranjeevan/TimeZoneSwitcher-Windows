using Microsoft.Data.Sqlite;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using TimeZoneSwitcher.Infrastructure.Database;

namespace TimeZoneSwitcher.Infrastructure.Repositories;

public sealed class RecentTimezonesRepository : IRecentTimezonesRepository
{
    private const int MaxStoredRecents = 20;
    private readonly SqliteDbContext _db;

    public RecentTimezonesRepository(SqliteDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<RecentTimezone>> GetRecentsAsync(int limit = MaxStoredRecents, CancellationToken ct = default)
    {
        var effectiveLimit = Math.Clamp(limit, 1, MaxStoredRecents);
        var list = new List<RecentTimezone>();

        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, IanaTimezoneId, LastUsedAt
            FROM RecentTimezone
            ORDER BY LastUsedAt DESC
            LIMIT @limit;
            """;
        cmd.Parameters.AddWithValue("@limit", effectiveLimit);

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new RecentTimezone
            {
                Id = reader.GetInt64(0),
                IanaTimezoneId = reader.GetString(1),
                LastUsedAt = DateTimeOffset.Parse(reader.GetString(2))
            });
        }

        return list;
    }

    public async Task RecordUsageAsync(string ianaTimezoneId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(ianaTimezoneId) || ianaTimezoneId.Length > 100)
            throw new ArgumentException("Invalid IANA timezone identifier.", nameof(ianaTimezoneId));

        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct).ConfigureAwait(false);

        await using (var upsert = conn.CreateCommand())
        {
            upsert.Transaction = tx;
            upsert.CommandText = """
                INSERT INTO RecentTimezone (IanaTimezoneId, LastUsedAt)
                VALUES (@id, @now)
                ON CONFLICT(IanaTimezoneId) DO UPDATE SET LastUsedAt = excluded.LastUsedAt;
                """;
            upsert.Parameters.AddWithValue("@id", ianaTimezoneId.Trim());
            upsert.Parameters.AddWithValue("@now", DateTimeOffset.UtcNow.ToString("O"));
            await upsert.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        // Enforce maximum 20 recent locations
        await using (var trim = conn.CreateCommand())
        {
            trim.Transaction = tx;
            trim.CommandText = """
                DELETE FROM RecentTimezone
                WHERE Id NOT IN (
                    SELECT Id FROM RecentTimezone ORDER BY LastUsedAt DESC LIMIT @max
                );
                """;
            trim.Parameters.AddWithValue("@max", MaxStoredRecents);
            await trim.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        await tx.CommitAsync(ct).ConfigureAwait(false);
    }

    public async Task RemoveRecentAsync(string ianaTimezoneId, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM RecentTimezone WHERE IanaTimezoneId = @id;";
        cmd.Parameters.AddWithValue("@id", ianaTimezoneId.Trim());
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task ClearRecentsAsync(CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM RecentTimezone;";
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }
}
