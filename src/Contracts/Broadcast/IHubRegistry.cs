namespace Orchestra.Contracts.Broadcast;

public interface IHubRegistry
{
    string DefaultHubName { get; }

    IReadOnlyDictionary<string, IHub> Hubs { get; }

    IHub GetHub(string? name = null);
}