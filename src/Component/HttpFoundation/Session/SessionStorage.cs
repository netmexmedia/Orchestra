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
        created.Start();
        return _sessions.GetOrAdd(created.Id, created);
    }

    public bool TryGet(string? sessionId, out ISession? session)
    {
        if (!string.IsNullOrWhiteSpace(sessionId) && _sessions.TryGetValue(sessionId, out var existing))
        {
            session = existing;
            return true;
        }

        session = null;
        return false;
    }

    public bool Migrate(ISession session, bool destroy = false)
    {
        if (session is not InMemorySession inMemory)
            return session.Migrate(destroy);

        var oldId = inMemory.Id;
        var migrated = inMemory.Migrate(destroy);
        if (migrated)
        {
            _sessions.TryRemove(oldId, out _);
            _sessions[inMemory.Id] = inMemory;
        }

        return migrated;
    }

    public bool Remove(string sessionId)
        => !string.IsNullOrWhiteSpace(sessionId) && _sessions.TryRemove(sessionId, out _);

    public void Clear() => _sessions.Clear();
}