namespace Orchestra.Contracts.Messenger;

public interface IMessageBus
{
    Task DispatchAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class;

    async Task<Envelope> DispatchEnvelopeAsync(
        object message,
        IEnumerable<IStamp>? stamps = null,
        CancellationToken cancellationToken = default)
    {
        var envelope = new Envelope(message, stamps);
        await DispatchAsync(envelope, cancellationToken);
        return envelope;
    }
}