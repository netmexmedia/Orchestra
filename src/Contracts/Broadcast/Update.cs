using Orchestra.Contracts.Broadcast.Exception;

namespace Orchestra.Contracts.Broadcast;

public sealed record Update
{
    public IReadOnlyList<string> Topics { get; init; }
    public string Data { get; init; }
    public bool Private { get; init; }
    public string? Id { get; init; }
    public string? Type { get; init; }
    public int? Retry { get; init; }

    public Update(
        IReadOnlyList<string> topics,
        string data,
        bool @private = false,
        string? id = null,
        string? type = null,
        int? retry = null)
    {
        if (topics is null || topics.Count == 0)
            throw new InvalidArgumentException("At least one topic must be provided for an Update.");

        var normalizedTopics = new string[topics.Count];
        for (var i = 0; i < topics.Count; i++)
        {
            var topic = topics[i];
            if (string.IsNullOrWhiteSpace(topic))
                throw new InvalidArgumentException($"Topic at index {i} cannot be null or whitespace.");

            normalizedTopics[i] = topic;
        }

        if (data is null)
            throw new InvalidArgumentException("Update data cannot be null.");

        if (retry is < 0)
            throw new InvalidArgumentException("Retry interval in milliseconds cannot be negative.");

        Topics = normalizedTopics;
        Data = data;
        Private = @private;
        Id = id;
        Type = type;
        Retry = retry;
    }

    public Update(
        string topic,
        string data,
        bool @private = false,
        string? id = null,
        string? type = null,
        int? retry = null)
        : this([topic], data, @private, id, type, retry)
    {
    }
}