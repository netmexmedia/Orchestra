using System.Text;
using System.Threading.Channels;
using Orchestra.Component.Process.Exception;

namespace Orchestra.Component.Process;

public sealed class InputStream : IAsyncEnumerable<ReadOnlyMemory<byte>>
{
    private readonly Channel<ReadOnlyMemory<byte>> _channel = Channel.CreateUnbounded<ReadOnlyMemory<byte>>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

    private Action<InputStream>? _onEmpty;
    private volatile bool _closed;

    public bool IsClosed => _closed;

    public void OnEmpty(Action<InputStream>? callback)
    {
        _onEmpty = callback;
    }

    public void Write(string data)
    {
        ArgumentNullException.ThrowIfNull(data);
        Write(Encoding.UTF8.GetBytes(data));
    }

    public void Write(ReadOnlyMemory<byte> data)
    {
        if (_closed)
        {
            throw new RuntimeException("Cannot write to a closed InputStream.");
        }

        if (!data.IsEmpty)
        {
            _channel.Writer.TryWrite(data);
        }
    }

    public void Close()
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        _channel.Writer.TryComplete();
    }

    public async IAsyncEnumerator<ReadOnlyMemory<byte>> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            if (!_channel.Reader.TryRead(out var chunk))
            {
                if (!_closed)
                {
                    _onEmpty?.Invoke(this);
                }

                if (!await _channel.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    yield break;
                }

                if (!_channel.Reader.TryRead(out chunk))
                {
                    continue;
                }
            }

            yield return chunk;
        }
    }
}
