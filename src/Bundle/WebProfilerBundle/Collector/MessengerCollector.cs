using Orchestra.Component.HttpFoundation;

namespace Orchestra.Bundle.WebProfilerBundle.Collector;

public sealed class MessengerCollector : IDataCollector
{
    private static readonly AsyncLocal<List<Dictionary<string, object?>>?> ScopedMessages = new();
    private Dictionary<string, object?> _data = new(StringComparer.Ordinal);

    public string Name => "messenger";
    public string Label => "Messenger";

    public void RecordDispatched(object message, string? transport = null, IEnumerable<string>? stamps = null)
    {
        ArgumentNullException.ThrowIfNull(message);
        var list = ScopedMessages.Value ??= [];
        list.Add(new Dictionary<string, object?>
        {
            ["message_type"] = message.GetType().FullName ?? message.GetType().Name,
            ["transport"] = transport ?? "sync",
            ["stamps"] = stamps?.ToList() ?? [],
            ["dispatched_at_utc"] = DateTime.UtcNow.ToString("HH:mm:ss.fff")
        });
    }

    public void Collect(Request request, Response response, System.Exception? exception = null)
    {
        var messages = ScopedMessages.Value?.ToList() ?? [];
        _data = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["message_count"] = messages.Count,
            ["messages"] = messages
        };
    }

    public IReadOnlyDictionary<string, object?> GetData() => _data;

    public void Reset()
    {
        ScopedMessages.Value = [];
        _data = new Dictionary<string, object?>(StringComparer.Ordinal);
    }
}