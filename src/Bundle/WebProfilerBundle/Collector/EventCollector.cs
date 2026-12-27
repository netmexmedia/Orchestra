using Orchestra.Component.HttpFoundation;

namespace Orchestra.Bundle.WebProfilerBundle.Collector;

public sealed class EventCollector : IDataCollector
{
    private static readonly AsyncLocal<List<Dictionary<string, object?>>?> ScopedEvents = new();
    private Dictionary<string, object?> _data = new(StringComparer.Ordinal);

    public string Name => "event";
    public string Label => "Events";

    public void RecordEvent(string eventName, int priority = 0)
    {
        var list = ScopedEvents.Value ??= [];
        list.Add(new Dictionary<string, object?>
        {
            ["event"] = eventName,
            ["priority"] = priority,
            ["timestamp_utc"] = DateTime.UtcNow.ToString("HH:mm:ss.fff")
        });
    }

    public void Collect(Request request, Response response, System.Exception? exception = null)
    {
        var events = ScopedEvents.Value?.ToList() ?? [];
        _data = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["event_count"] = events.Count,
            ["events"] = events
        };
    }

    public IReadOnlyDictionary<string, object?> GetData() => _data;

    public void Reset()
    {
        ScopedEvents.Value = [];
        _data = new Dictionary<string, object?>(StringComparer.Ordinal);
    }
}