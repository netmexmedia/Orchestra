using System.Collections.Concurrent;

namespace Orchestra.Component.HttpFoundation.Session;

public class SessionStorage
{
    private readonly ConcurrentDictionary<string, InMemorySession> _sessions = new(StringComparer.Ordinal);

    public ISession GetOrCreate(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId) && _sessions.TryGetValue(sessionId, out var existing))
            return existing;

        var created = new InMemorySession();
        _sessions[created.Id] = created;
        return created;
    }
}