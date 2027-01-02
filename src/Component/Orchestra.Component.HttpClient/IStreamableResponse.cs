using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public interface IStreamableResponse : IResponse
{
    IAsyncEnumerable<IChunk> StreamChunksAsync(TimeSpan? timeout, CancellationToken cancellationToken);
}