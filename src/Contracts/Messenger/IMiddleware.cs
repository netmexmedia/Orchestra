using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Contracts.Messenger;

public interface IMiddleware
{
    Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default);
}