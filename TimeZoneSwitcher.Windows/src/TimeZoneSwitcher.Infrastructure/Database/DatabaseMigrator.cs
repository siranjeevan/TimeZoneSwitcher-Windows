using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace TimeZoneSwitcher.Infrastructure.Database;

public sealed class DatabaseMigrator
{
    private readonly SqliteDbContext _dbContext;
    private readonly ILogger<DatabaseMigrator> _logger;

    public DatabaseMigrator(SqliteDbContext dbContext, ILogger<DatabaseMigrator> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        try
        {
            await ApplyMigrationsAsync(ct).ConfigureAwait(false);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 11 or 26) // Corrupt or not a DB
        {
            _logger.LogError(ex, "SQLite database appears corrupted at {Path}. Backing up and recreating.", _dbContext.DatabasePath);
            SqliteConnection.ClearAllPools();

            if (File.Exists(_dbContext.DatabasePath))
            {
                var backupPath = $"{_dbContext.DatabasePath}.corrupt.{DateTime.UtcNow:yyyyMMddHHmmss}";
                File.Move(_dbContext.DatabasePath, backupPath, overwrite: true);
            }

            await ApplyMigrationsAsync(ct).ConfigureAwait(false);
        }
    }

    private async Task ApplyMigrationsAsync(CancellationToken ct)
    {
        await using var conn = await _dbContext.OpenConnectionAsync(ct).ConfigureAwait(false);

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS SchemaMigrations (
                    Version INTEGER PRIMARY KEY,
                    AppliedAt TEXT NOT NULL
                );
                """;
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        var currentVersion = await GetCurrentVersionAsync(conn, ct).ConfigureAwait(false);

        if (currentVersion < 1)
        {
            await ApplyV1Async(conn, ct).ConfigureAwait(false);
        }
    }

    private static async Task<int> GetCurrentVersionAsync(SqliteConnection conn, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(MAX(Version), 0) FROM SchemaMigrations;";
        var result = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return Convert.ToInt32(result);
    }

    private async Task ApplyV1Async(SqliteConnection conn, CancellationToken ct)
    {
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct).ConfigureAwait(false);

        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS TimezoneFavorite (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                IanaTimezoneId TEXT NOT NULL UNIQUE,
                DisplayOrder INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_TimezoneFavorite_DisplayOrder
                ON TimezoneFavorite (DisplayOrder);

            CREATE TABLE IF NOT EXISTS RecentTimezone (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                IanaTimezoneId TEXT NOT NULL UNIQUE,
                LastUsedAt TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_RecentTimezone_LastUsedAt
                ON RecentTimezone (LastUsedAt DESC);

            CREATE TABLE IF NOT EXISTS ApplicationSettings (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS PinnedTimezone (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                IanaTimezoneId TEXT NOT NULL UNIQUE,
                DisplayOrder INTEGER NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_PinnedTimezone_DisplayOrder
                ON PinnedTimezone (DisplayOrder);

            INSERT OR IGNORE INTO TimezoneFavorite (IanaTimezoneId, DisplayOrder, CreatedAt)
            VALUES
                ('Asia/Kolkata', 0, @now),
                ('America/Los_Angeles', 1, @now);

            INSERT OR IGNORE INTO PinnedTimezone (IanaTimezoneId, DisplayOrder)
            VALUES
                ('Asia/Kolkata', 0),
                ('America/Los_Angeles', 1);

            INSERT INTO SchemaMigrations (Version, AppliedAt)
            VALUES (1, @now);
            """;
        cmd.Parameters.AddWithValue("@now", DateTimeOffset.UtcNow.ToString("O"));
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);

        _logger.LogInformation("Applied SQLite schema migration v1.");
    }
}
