using Microsoft.EntityFrameworkCore;

namespace Orchestra.Bridge.EntityFrameworkCore.Migration;

public abstract class AbstractMigration : IMigration
{
    private readonly List<string> _queuedSql = [];

    public virtual string Version => GetType().Name.Replace("Version", "", StringComparison.Ordinal);
    public virtual string Description => string.Empty;

    public abstract void Up();
    public virtual void Down() { }

    protected void AddSql(string sql) => _queuedSql.Add(sql);

    public async Task ExecuteUpAsync(OrchestraEntityManager em, CancellationToken cancellationToken = default)
    {
        _queuedSql.Clear();
        Up();
        await FlushSqlAsync(em, cancellationToken);
    }

    public async Task ExecuteDownAsync(OrchestraEntityManager em, CancellationToken cancellationToken = default)
    {
        _queuedSql.Clear();
        Down();
        await FlushSqlAsync(em, cancellationToken);
    }

    private async Task FlushSqlAsync(OrchestraEntityManager em, CancellationToken cancellationToken)
    {
        foreach (var sql in _queuedSql)
        {
            await em.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        }
        _queuedSql.Clear();
    }
}