using Microsoft.Data.Sqlite;
using TimeZoneSwitcher.Core.Interfaces;
using TimeZoneSwitcher.Core.Models;
using TimeZoneSwitcher.Infrastructure.Database;

namespace TimeZoneSwitcher.Infrastructure.Repositories;

public sealed class FavoritesRepository : IFavoritesRepository
{
    private readonly SqliteDbContext _db;

    public FavoritesRepository(SqliteDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TimezoneFavorite>> GetFavoritesAsync(CancellationToken ct = default)
    {
        var list = new List<TimezoneFavorite>();
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, IanaTimezoneId, DisplayOrder, CreatedAt FROM TimezoneFavorite ORDER BY DisplayOrder ASC, Id ASC;";

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new TimezoneFavorite
            {
                Id = reader.GetInt64(0),
                IanaTimezoneId = reader.GetString(1),
                DisplayOrder = reader.GetInt32(2),
                CreatedAt = DateTimeOffset.Parse(reader.GetString(3))
            });
        }
        return list;
    }

    public async Task AddFavoriteAsync(string ianaTimezoneId, CancellationToken ct = default)
    {
        ValidateIanaId(ianaTimezoneId);
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);

        await using var maxCmd = conn.CreateCommand();
        maxCmd.CommandText = "SELECT COALESCE(MAX(DisplayOrder), -1) + 1 FROM TimezoneFavorite;";
        var nextOrder = Convert.ToInt32(await maxCmd.ExecuteScalarAsync(ct).ConfigureAwait(false));

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT OR IGNORE INTO TimezoneFavorite (IanaTimezoneId, DisplayOrder, CreatedAt)
            VALUES (@id, @order, @now);
            """;
        cmd.Parameters.AddWithValue("@id", ianaTimezoneId.Trim());
        cmd.Parameters.AddWithValue("@order", nextOrder);
        cmd.Parameters.AddWithValue("@now", DateTimeOffset.UtcNow.ToString("O"));
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task RemoveFavoriteAsync(string ianaTimezoneId, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM TimezoneFavorite WHERE IanaTimezoneId = @id;";
        cmd.Parameters.AddWithValue("@id", ianaTimezoneId.Trim());
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task ReorderFavoritesAsync(IReadOnlyList<string> orderedIanaIds, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct).ConfigureAwait(false);

        for (int i = 0; i < orderedIanaIds.Count; i++)
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE TimezoneFavorite SET DisplayOrder = @order WHERE IanaTimezoneId = @id;";
            cmd.Parameters.AddWithValue("@order", i);
            cmd.Parameters.AddWithValue("@id", orderedIanaIds[i]);
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        await tx.CommitAsync(ct).ConfigureAwait(false);
    }

    public async Task<bool> IsFavoriteAsync(string ianaTimezoneId, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM TimezoneFavorite WHERE IanaTimezoneId = @id;";
        cmd.Parameters.AddWithValue("@id", ianaTimezoneId.Trim());
        var count = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
        return count > 0;
    }

    public async Task<IReadOnlyList<PinnedTimezone>> GetPinnedAsync(CancellationToken ct = default)
    {
        var list = new List<PinnedTimezone>();
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, IanaTimezoneId, DisplayOrder FROM PinnedTimezone ORDER BY DisplayOrder ASC, Id ASC;";

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new PinnedTimezone
            {
                Id = reader.GetInt64(0),
                IanaTimezoneId = reader.GetString(1),
                DisplayOrder = reader.GetInt32(2)
            });
        }
        return list;
    }

    public async Task PinAsync(string ianaTimezoneId, CancellationToken ct = default)
    {
        ValidateIanaId(ianaTimezoneId);
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);

        await using var maxCmd = conn.CreateCommand();
        maxCmd.CommandText = "SELECT COALESCE(MAX(DisplayOrder), -1) + 1 FROM PinnedTimezone;";
        var nextOrder = Convert.ToInt32(await maxCmd.ExecuteScalarAsync(ct).ConfigureAwait(false));

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT OR IGNORE INTO PinnedTimezone (IanaTimezoneId, DisplayOrder)
            VALUES (@id, @order);
            """;
        cmd.Parameters.AddWithValue("@id", ianaTimezoneId.Trim());
        cmd.Parameters.AddWithValue("@order", nextOrder);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task UnpinAsync(string ianaTimezoneId, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM PinnedTimezone WHERE IanaTimezoneId = @id;";
        cmd.Parameters.AddWithValue("@id", ianaTimezoneId.Trim());
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task ReorderPinnedAsync(IReadOnlyList<string> orderedIanaIds, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct).ConfigureAwait(false);

        for (int i = 0; i < orderedIanaIds.Count; i++)
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE PinnedTimezone SET DisplayOrder = @order WHERE IanaTimezoneId = @id;";
            cmd.Parameters.AddWithValue("@order", i);
            cmd.Parameters.AddWithValue("@id", orderedIanaIds[i]);
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        await tx.CommitAsync(ct).ConfigureAwait(false);
    }

    private static void ValidateIanaId(string ianaTimezoneId)
    {
        if (string.IsNullOrWhiteSpace(ianaTimezoneId) || ianaTimezoneId.Length > 100)
            throw new ArgumentException("Invalid IANA timezone identifier.", nameof(ianaTimezoneId));
    }
}
