using System.Diagnostics;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Middleware;

public sealed record DispatchedMessageTrace(
    Envelope InputEnvelope,
    Envelope? OutputEnvelope,
    TimeSpan Duration,
    System.Exception? Exception);

public sealed class TraceableMiddleware : IMiddleware
{
    private readonly Lock _lock = new();
    private readonly List<DispatchedMessageTrace> _traces = [];

    public IReadOnlyList<DispatchedMessageTrace> Traces
    {
        get
        {
            lock (_lock)
                return [.. _traces];
        }
    }

    public void Reset()
    {
        lock (_lock)
            _traces.Clear();
    }

    public async Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(next);

        var start = Stopwatch.GetTimestamp();
        try
        {
            var output = await next(envelope, cancellationToken);
            var elapsed = Stopwatch.GetElapsedTime(start);

            lock (_lock)
                _traces.Add(new DispatchedMessageTrace(envelope, output, elapsed, null));

            return output;
        }
        catch (System.Exception ex)
        {
            var elapsed = Stopwatch.GetElapsedTime(start);

            lock (_lock)
                _traces.Add(new DispatchedMessageTrace(envelope, null, elapsed, ex));

            throw;
        }
    }
}