namespace Orchestra.Contracts.HttpClient;

public interface IChunk
{
    bool IsTimeout { get; }

    bool IsFirst { get; }

    bool IsLast { get; }

    ReadOnlyMemory<byte> Content { get; }

    long Offset { get; }

    string? Error { get; }
}