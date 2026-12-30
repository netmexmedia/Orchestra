using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;
using MiddlewareNext = Orchestra.Contracts.Messenger.Stamp.MiddlewareNext;

namespace Orchestra.Component.Messenger.Middleware;

public sealed class FailedMessageProcessingMiddleware : IMiddleware
{
    public Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(next);

        var failureStamp = envelope.Last<SentToFailureTransportStamp>();
        if (failureStamp is not null)
        {
            envelope = envelope
                .WithoutAll<ReceivedStamp>()
                .With(new ReceivedStamp(failureStamp.OriginalReceiverName));
        }

        return next(envelope, cancellationToken);
    }
}