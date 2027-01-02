namespace Orchestra.Component.Messenger.Handler;

public record RegisteredHandler(
    Type MessageType,
    Func<object, CancellationToken, Task> Callback,
    int Priority = 0,
    bool IsAsync = false,
    string? HandlerName = null,
    Func<object, CancellationToken, Task<object?>>? ResultCallback = null,
    string? Bus = null,
    string? FromTransport = null)
{
    public string EffectiveName => HandlerName ?? MessageType.Name;

    public async Task<object?> InvokeAsync(object message, CancellationToken cancellationToken = default)
    {
        if (ResultCallback is not null)
            return await ResultCallback(message, cancellationToken);

        await Callback(message, cancellationToken);
        return null;
    }

    public static RegisteredHandler FromHandler<TMessage>(
        Contracts.Messenger.IMessageHandler<TMessage> handler,
        int priority = 0,
        bool isAsync = false,
        string? bus = null,
        string? fromTransport = null)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        return new RegisteredHandler(
            typeof(TMessage),
            (msg, ct) => handler.HandleAsync((TMessage)msg, ct),
            priority,
            isAsync,
            handler.GetType().FullName ?? handler.GetType().Name,
            null,
            bus,
            fromTransport);
    }

    public static RegisteredHandler FromHandler<TMessage, TResult>(
        Contracts.Messenger.IMessageHandler<TMessage, TResult> handler,
        int priority = 0,
        bool isAsync = false,
        string? bus = null,
        string? fromTransport = null)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        return new RegisteredHandler(
            typeof(TMessage),
            (msg, ct) => handler.HandleAsync((TMessage)msg, ct),
            priority,
            isAsync,
            handler.GetType().FullName ?? handler.GetType().Name,
            async (msg, ct) => await handler.HandleAsync((TMessage)msg, ct),
            bus,
            fromTransport);
    }
}
