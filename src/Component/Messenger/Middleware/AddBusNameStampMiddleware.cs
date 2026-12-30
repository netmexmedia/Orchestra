using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Middleware;

public sealed class AddBusNameStampMiddleware(string busName) : IMiddleware
{
    public string BusName { get; } = !string.IsNullOrWhiteSpace(busName)
        ? busName
        : throw new ArgumentException("Bus name cannot be empty.", nameof(busName));

    public Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(next);

        if (!envelope.Has<BusNameStamp>())
            envelope = envelope.With(new BusNameStamp(BusName));

        return next(envelope, cancellationToken);
    }
}