using Orchestra.Component.Messenger.Exception;
using Orchestra.Component.Messenger.Handler;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;
using MiddlewareNext = Orchestra.Contracts.Messenger.Stamp.MiddlewareNext;

namespace Orchestra.Component.Messenger.Middleware;

public sealed class HandleMessageMiddleware(
    IHandlersLocator handlersLocator,
    bool allowNoHandlers = false) : IMiddleware
{
    private readonly IHandlersLocator _handlersLocator = handlersLocator ?? throw new ArgumentNullException(nameof(handlersLocator));

    public async Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(next);

        var handlers = _handlersLocator.GetHandlers(envelope);
        if (handlers.Count == 0)
        {
            if (!allowNoHandlers)
                throw new NoHandlerForMessageException(envelope.Message.GetType());

            return await next(envelope, cancellationToken);
        }

        var current = envelope;
        var exceptions = new List<System.Exception>();

        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (MessageHasAlreadyBeenHandledBy(current, handler))
                continue;

            try
            {
                var result = await handler.InvokeAsync(current.Message, cancellationToken);
                current = current.With(new HandledStamp(result, handler.EffectiveName));
            }
            catch (System.Exception ex) when (ex is not OperationCanceledException)
            {
                var actual = ex is System.Reflection.TargetInvocationException tie && tie.InnerException is not null
                    ? tie.InnerException
                    : ex;

                exceptions.Add(actual);
            }
        }

        if (exceptions.Count > 0)
            throw new HandlerFailedException(current, exceptions);

        return await next(current, cancellationToken);
    }

    private static bool MessageHasAlreadyBeenHandledBy(Envelope envelope, RegisteredHandler handler)
        => envelope.All<HandledStamp>().Any(s => string.Equals(s.HandlerName, handler.EffectiveName, StringComparison.Ordinal));
}
