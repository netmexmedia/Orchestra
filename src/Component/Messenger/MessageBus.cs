using System.Threading.Channels;
using Orchestra.Component.Messenger.Exception;
using Orchestra.Component.Messenger.Handler;
using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger;

public class MessageBus : IMessageBus
{
    private readonly Dictionary<Type, List<RegisteredHandler>> _handlers = new();
    private readonly Channel<object> _asyncQueue = Channel.CreateUnbounded<object>();

    public int PendingCount => _asyncQueue.Reader.Count;

    public void AddHandler(RegisteredHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (!_handlers.TryGetValue(handler.MessageType, out var list))
        {
            list = [];
            _handlers[handler.MessageType] = list;
        }

        list.Add(handler);
        _handlers[handler.MessageType] = list.OrderByDescending(h => h.Priority).ToList();
    }

    public async Task DispatchAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        var messageType = message.GetType();
        if (!_handlers.TryGetValue(messageType, out var handlers) || handlers.Count == 0)
        {
            throw new NoHandlerForMessageException(messageType);
        }

        var hasAsync = false;

        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (handler.IsAsync)
            {
                hasAsync = true;
                continue;
            }

            await handler.Callback(message, cancellationToken);
        }

        if (hasAsync)
        {
            await _asyncQueue.Writer.WriteAsync(message, cancellationToken);
        }
    }

    public async Task<int> ConsumeAsync(int? maxMessages = null, CancellationToken cancellationToken = default)
    {
        var processed = 0;

        while (await _asyncQueue.Reader.WaitToReadAsync(cancellationToken))
        {
            while (_asyncQueue.Reader.TryRead(out var message))
            {
                await ProcessAsyncHandlersAsync(message, cancellationToken);

                processed++;
                if (maxMessages.HasValue && processed >= maxMessages.Value)
                    return processed;
            }
        }

        return processed;
    }

    public async Task<int> DrainAsync(CancellationToken cancellationToken = default)
    {
        var processed = 0;

        while (_asyncQueue.Reader.TryRead(out var message))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await ProcessAsyncHandlersAsync(message, cancellationToken);
            processed++;
        }

        return processed;
    }

    private async Task ProcessAsyncHandlersAsync(object message, CancellationToken cancellationToken)
    {
        if (_handlers.TryGetValue(message.GetType(), out var handlers))
        {
            foreach (var handler in handlers.Where(h => h.IsAsync))
            {
                await handler.Callback(message, cancellationToken);
            }
        }
    }
}
