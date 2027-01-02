using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public sealed class Chunk : IChunk
{
    public bool IsTimeout { get; }
    public bool IsFirst { get; }
    public bool IsLast { get; }
    public ReadOnlyMemory<byte> Content { get; }
    public long Offset { get; }
    public string? Error { get; }

    public Chunk(
        ReadOnlyMemory<byte> content,
        long offset,
        bool isFirst = false,
        bool isLast = false,
        bool isTimeout = false,
        string? error = null)
    {
        Content = content;
        Offset = offset;
        IsFirst = isFirst;
        IsLast = isLast;
        IsTimeout = isTimeout;
        Error = error;
    }

    public static Chunk First() => new(ReadOnlyMemory<byte>.Empty, 0, isFirst: true);

    public static Chunk Data(ReadOnlyMemory<byte> content, long offset) => new(content, offset);

    public static Chunk Last(long offset) => new(ReadOnlyMemory<byte>.Empty, offset, isLast: true);

    public static Chunk Timeout(long offset, string? error = null) => new(ReadOnlyMemory<byte>.Empty, offset, isTimeout: true, error: error);

    public static Chunk Failure(long offset, string error) => new(ReadOnlyMemory<byte>.Empty, offset, isLast: true, error: error);
}