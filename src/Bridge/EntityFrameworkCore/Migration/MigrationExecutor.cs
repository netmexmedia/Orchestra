using System.Data;
using Microsoft.EntityFrameworkCore;

namespace Orchestra.Bridge.EntityFrameworkCore.Migration;

public class MigrationExecutor(OrchestraEntityManager em, IEnumerable<IMigration> migrations)
{
    private const string TrackingTable = "ef_migration_versions";

    public IReadOnlyList<IMigration> AllMigrations { get; } = migrations
        .OrderBy(m => m.Version, StringComparer.Ordinal)
        .ToList();

    public async Task EnsureTrackingTableAsync(CancellationToken cancellationToken = default)
    {
        var sql = $"""
            CREATE TABLE IF NOT EXISTS {TrackingTable} (
                version VARCHAR(191) NOT NULL PRIMARY KEY,
                executed_at VARCHAR(64) NOT NULL
            );
            """;

        await em.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }

    public async Task<HashSet<string>> GetExecutedVersionsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureTrackingTableAsync(cancellationToken);

        var executed = new HashSet<string>(StringComparer.Ordinal);
        var conn = em.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT version FROM {TrackingTable};";

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            executed.Add(reader.GetString(0));
        }

        return executed;
    }

    public async Task<IReadOnlyList<IMigration>> MigrateAsync(CancellationToken cancellationToken = default)
    {
        var executed = await GetExecutedVersionsAsync(cancellationToken);
        var newlyExecuted = new List<IMigration>();

        foreach (var migration in AllMigrations)
        {
            if (executed.Contains(migration.Version))
                continue;

            await migration.ExecuteUpAsync(em, cancellationToken);

            await em.Database.ExecuteSqlRawAsync(
                $"INSERT INTO {TrackingTable} (version, executed_at) VALUES ({{0}}, {{1}});",
                [migration.Version, DateTime.UtcNow.ToString("O")],
                cancellationToken);

            newlyExecuted.Add(migration);
        }

        return newlyExecuted;
    }

    public async Task<IMigration?> RollbackLastAsync(CancellationToken cancellationToken = default)
    {
        var executed = await GetExecutedVersionsAsync(cancellationToken);
        var lastExecuted = AllMigrations.LastOrDefault(m => executed.Contains(m.Version));

        if (lastExecuted is null)
            return null;

        await lastExecuted.ExecuteDownAsync(em, cancellationToken);

        await em.Database.ExecuteSqlRawAsync(
            $"DELETE FROM {TrackingTable} WHERE version = {{0}};",
            [lastExecuted.Version],
            cancellationToken);

        return lastExecuted;
    }
}
