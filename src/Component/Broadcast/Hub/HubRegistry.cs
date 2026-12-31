using Orchestra.Component.Broadcast.Exception;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast.Hub;

public sealed class HubRegistry : IHubRegistry
{
    private readonly Dictionary<string, IHub> _hubs;

    public HubRegistry(
        IReadOnlyDictionary<string, IHub> hubs,
        string defaultHubName = BroadcastConstants.DefaultHubName)
    {
        if (hubs is null || hubs.Count == 0)
            throw new InvalidArgumentException("HubRegistry requires at least one registered hub.");

        if (string.IsNullOrWhiteSpace(defaultHubName))
            throw new InvalidArgumentException("Default hub name cannot be null or whitespace.");

        var copy = new Dictionary<string, IHub>(StringComparer.Ordinal);
        foreach (var (name, hub) in hubs)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidArgumentException("Hub name cannot be null or whitespace.");

            copy[name] = hub ?? throw new InvalidArgumentException($"Hub '{name}' cannot be null.");
        }

        if (!copy.ContainsKey(defaultHubName))
            throw new InvalidArgumentException($"Default hub '{defaultHubName}' is not registered in HubRegistry.");

        _hubs = copy;
        DefaultHubName = defaultHubName;
    }

    public HubRegistry(IHub defaultHub, string defaultHubName = BroadcastConstants.DefaultHubName)
        : this(new Dictionary<string, IHub> { [defaultHubName] = defaultHub }, defaultHubName)
    {
    }

    public string DefaultHubName { get; }

    public IReadOnlyDictionary<string, IHub> Hubs => _hubs;

    public IHub GetHub(string? name = null)
    {
        var targetName = string.IsNullOrWhiteSpace(name) ? DefaultHubName : name;
        if (_hubs.TryGetValue(targetName, out var hub))
            return hub;

        throw new InvalidArgumentException(
            $"The broadcast hub '{targetName}' does not exist. Available hubs: {string.Join(", ", _hubs.Keys)}.");
    }
}