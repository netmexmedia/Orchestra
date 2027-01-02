namespace Orchestra.Contracts.Messenger.Stamp;

public delegate Task<Envelope> MiddlewareNext(Envelope envelope, CancellationToken cancellationToken);