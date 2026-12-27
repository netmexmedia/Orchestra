namespace Orchestra.Bridge.EntityFrameworkCore.Profiling;

public sealed class InMemoryDbQueryLogger : IDbQueryLogger
{
    private static readonly AsyncLocal<List<DbQueryRecord>?> ScopedQueries = new();
    private readonly List<DbQueryRecord> _fallback = [];

    private List<DbQueryRecord> CurrentList
    {
        get
        {
            if (ScopedQueries.Value is null)
                ScopedQueries.Value = _fallback;
            return ScopedQueries.Value;
        }
    }

    public IReadOnlyList<DbQueryRecord> Queries => CurrentList.ToList();

    public void BeginRequestScope()
    {
        ScopedQueries.Value = [];
    }

    public void Record(DbQueryRecord query)
    {
        lock (CurrentList)
        {
            CurrentList.Add(query);
        }
    }

    public void Clear()
    {
        lock (CurrentList)
        {
            CurrentList.Clear();
        }
    }
}