namespace Orchestra.Contracts.Messenger;

public delegate Task<Envelope> MiddlewareNext(Envelope envelope, CancellationToken cancellationToken);