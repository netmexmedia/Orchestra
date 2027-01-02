namespace Orchestra.Component.HttpFoundation;

public class StreamedResponse : Response
{
    private readonly Func<Stream, CancellationToken, Task>? _asyncCallback;
    private readonly Action<Stream>? _syncCallback;
    private int _isSent;

    public bool IsSent => Volatile.Read(ref _isSent) == 1;

    public StreamedResponse(
        Func<Stream, CancellationToken, Task> callback,
        int statusCode = HttpStatusCodes.Ok,
        IDictionary<string, object?>? headers = null)
        : base(string.Empty, statusCode, headers)
    {
        _asyncCallback = callback ?? throw new ArgumentNullException(nameof(callback));
    }

    public StreamedResponse(
        Action<Stream> callback,
        int statusCode = HttpStatusCodes.Ok,
        IDictionary<string, object?>? headers = null)
        : base(string.Empty, statusCode, headers)
    {
        _syncCallback = callback ?? throw new ArgumentNullException(nameof(callback));
    }

    public async Task SendContentAsync(Stream outputStream, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _isSent, 1) != 0)
            return;

        if (_asyncCallback is not null)
        {
            await _asyncCallback(outputStream, cancellationToken);
        }
        else
        {
            _syncCallback?.Invoke(outputStream);
        }

        await outputStream.FlushAsync(cancellationToken);
    }
}