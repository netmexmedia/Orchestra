namespace Orchestra.Contracts.Messenger;

public interface IMessageBus
{
    Task DispatchAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class;

    Task<Envelope> DispatchEnvelopeAsync(
        object message,
        IEnumerable<IStamp>? stamps = null,
        CancellationToken cancellationToken = default);
}