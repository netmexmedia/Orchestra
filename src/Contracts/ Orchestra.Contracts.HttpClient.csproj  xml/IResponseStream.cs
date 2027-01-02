namespace Orchestra.Contracts.HttpClient;

public interface IResponseStream : IAsyncEnumerable<(IResponse Response, IChunk Chunk)>
{
}