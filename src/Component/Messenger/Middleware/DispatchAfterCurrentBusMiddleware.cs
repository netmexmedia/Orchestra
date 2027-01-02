using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Middleware;

public sealed class DispatchAfterCurrentBusMiddleware : IMiddleware
{
    private static readonly AsyncLocal<Queue<(Envelope Envelope, IMessageBus Bus)>?> DeferredQueue = new();

    public async Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(next);

        var isRootCall = DeferredQueue.Value is null;
        if (isRootCall)
            DeferredQueue.Value = new Queue<(Envelope, IMessageBus)>();

        try
        {
            var result = await next(envelope, cancellationToken);

            if (isRootCall)
            {
                var queue = DeferredQueue.Value!;
                while (queue.TryDequeue(out var item))
                {
                    await item.Bus.DispatchEnvelopeAsync(
                        item.Envelope.WithoutAll<DispatchAfterCurrentBusStamp>(),
                        cancellationToken: cancellationToken);
                }
            }

            return result;
        }
        finally
        {
            if (isRootCall)
                DeferredQueue.Value = null;
        }
    }

    public bool TryDefer(Envelope envelope, IMessageBus bus)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(bus);

        var queue = DeferredQueue.Value;
        if (queue is null || !envelope.Has<DispatchAfterCurrentBusStamp>())
            return false;

        queue.Enqueue((envelope, bus));
        return true;
    }
}