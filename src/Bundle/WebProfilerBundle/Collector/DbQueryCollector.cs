using Orchestra.Bridge.EntityFrameworkCore.Profiling;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Bundle.WebProfilerBundle.Collector;

public sealed class DbQueryCollector(IDbQueryLogger? queryLogger = null) : IDataCollector
{
    private Dictionary<string, object?> _data = new(StringComparer.Ordinal);

    public string Name => "db";
    public string Label => "Database";

    public void BeginRequest()
    {
        if (queryLogger is InMemoryDbQueryLogger scopedLogger)
            scopedLogger.BeginRequestScope();
        else
            queryLogger?.Clear();
    }

    public void Collect(Request request, Response response, System.Exception? exception = null)
    {
        var queries = queryLogger?.Queries ?? [];
        var totalDurationMs = Math.Round(queries.Sum(q => q.DurationMs), 2);
        var errorCount = queries.Count(q => q.IsError);

        _data = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["query_count"] = queries.Count,
            ["total_duration_ms"] = totalDurationMs,
            ["error_count"] = errorCount,
            ["queries"] = queries.Select(q => new Dictionary<string, object?>
            {
                ["sql"] = q.Sql,
                ["parameters"] = q.Parameters.ToDictionary(k => k.Key, v => v.Value?.ToString() ?? "NULL"),
                ["duration_ms"] = Math.Round(q.DurationMs, 3),
                ["is_error"] = q.IsError,
                ["error_message"] = q.ErrorMessage
            }).ToList()
        };
    }

    public IReadOnlyDictionary<string, object?> GetData() => _data;

    public void Reset()
    {
        _data = new Dictionary<string, object?>(StringComparer.Ordinal);
        BeginRequest();
    }
}