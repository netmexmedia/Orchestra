using System.Threading.Channels;
using Orchestra.Component.HttpClient.Exception;
using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public sealed class ResponseStream : IResponseStream
{
    private readonly IReadOnlyList<IStreamableResponse> _responses;
    private readonly TimeSpan? _timeout;

    public ResponseStream(IEnumerable<IResponse> responses, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(responses);

        var list = new List<IStreamableResponse>();
        foreach (var response in responses)
        {
            if (response is not IStreamableResponse streamable)
            {
                throw new InvalidArgumentException($"Response of type '{response.GetType().FullName}' does not support multiplexed streaming.");
            }
            list.Add(streamable);
        }

        _responses = list;
        _timeout = timeout;
    }

    public async IAsyncEnumerator<(IResponse Response, IChunk Chunk)> GetAsyncEnumerator(
        CancellationToken cancellationToken = default)
    {
        if (_responses.Count == 0)
        {
            yield break;
        }

        var channel = Channel.CreateUnbounded<(IResponse Response, IChunk Chunk)>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var tasks = new Task[_responses.Count];

        for (var i = 0; i < _responses.Count; i++)
        {
            var resp = _responses[i];
            tasks[i] = PumpResponseAsync(resp, channel.Writer, linkedCts.Token);
        }

        _ = Task.WhenAll(tasks).ContinueWith(
            static (_, state) => ((ChannelWriter<(IResponse, IChunk)>)state!).TryComplete(),
            channel.Writer,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return item;
            }
        }
        finally
        {
            await linkedCts.CancelAsync().ConfigureAwait(false);
        }
    }

    private async Task PumpResponseAsync(
        IStreamableResponse response,
        ChannelWriter<(IResponse Response, IChunk Chunk)> writer,
        CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var chunk in response.StreamChunksAsync(_timeout, cancellationToken).ConfigureAwait(false))
            {
                await writer.WriteAsync((response, chunk), cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (System.Exception ex)
        {
            await writer.WriteAsync((response, Chunk.Failure(0, ex.Message)), CancellationToken.None).ConfigureAwait(false);
        }
    }
}
