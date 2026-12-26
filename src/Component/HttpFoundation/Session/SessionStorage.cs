using System.Collections.Concurrent;

namespace Orchestra.Component.HttpFoundation.Session;

public class SessionStorage
{
    private readonly ConcurrentDictionary<string, InMemorySession> _sessions = new(StringComparer.Ordinal);

    public int Count => _sessions.Count;

    public ISession GetOrCreate(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId) && _sessions.TryGetValue(sessionId, out var existing))
            return existing;

        var created = new InMemorySession();
        _sessions[created.Id] = created;
        return created;
    }

    public bool Remove(string sessionId)
        => !string.IsNullOrWhiteSpace(sessionId) && _sessions.TryRemove(sessionId, out _);
}