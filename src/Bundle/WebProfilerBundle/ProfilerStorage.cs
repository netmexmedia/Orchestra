using System.Collections.Concurrent;

namespace Orchestra.Bundle.WebProfilerBundle;

public class ProfilerStorage
{
    private readonly ConcurrentDictionary<string, RequestProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentQueue<string> _order = new();
    private const int MaxProfiles = 50;

    public void Save(RequestProfile profile)
    {
        _profiles[profile.Token] = profile;
        _order.Enqueue(profile.Token);

        while (_order.Count > MaxProfiles && _order.TryDequeue(out var oldest))
        {
            _profiles.TryRemove(oldest, out _);
        }
    }

    public RequestProfile? Find(string token)
        => _profiles.GetValueOrDefault(token);

    public IEnumerable<RequestProfile> Latest(int count = 10)
        => _profiles.Values.OrderByDescending(p => p.TimestampUtc).Take(count);
}