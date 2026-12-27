namespace Orchestra.Bridge.EntityFrameworkCore.Profiling;

public interface IDbQueryLogger
{
    IReadOnlyList<DbQueryRecord> Queries { get; }
    void Record(DbQueryRecord query);
    void Clear();
}