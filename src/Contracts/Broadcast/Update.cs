namespace Orchestra.Contracts.Broadcast;

public record Update(
    IReadOnlyList<string> Topics,
    string Data,
    bool Private = false,
    string? Id = null,
    string? Type = null
)
{
    public Update(string topic, string data, bool @private = false, string? id = null, string? type = null)
        : this([topic], data, @private, id, type)
    {
    }
}
