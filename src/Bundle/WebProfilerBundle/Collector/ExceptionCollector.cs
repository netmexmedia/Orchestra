using Orchestra.Component.HttpFoundation;

namespace Orchestra.Bundle.WebProfilerBundle.Collector;

public sealed class ExceptionCollector : IDataCollector
{
    private Dictionary<string, object?> _data = new(StringComparer.Ordinal);

    public string Name => "exception";
    public string Label => "Exception";

    public void Collect(Request request, Response response, System.Exception? exception = null)
    {
        var captured = exception ?? request.Attributes.Get<System.Exception>("_profiler.exception");

        if (captured is null)
        {
            _data = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["has_exception"] = false
            };
            return;
        }

        _data = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["has_exception"] = true,
            ["type"] = captured.GetType().FullName ?? captured.GetType().Name,
            ["message"] = captured.Message,
            ["stack_trace"] = captured.StackTrace ?? string.Empty,
            ["inner_exception"] = captured.InnerException is not null
                ? $"{captured.InnerException.GetType().Name}: {captured.InnerException.Message}"
                : null
        };
    }

    public IReadOnlyDictionary<string, object?> GetData() => _data;

    public void Reset() => _data = new Dictionary<string, object?>(StringComparer.Ordinal);
}