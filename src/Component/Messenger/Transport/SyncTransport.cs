using System.Runtime.CompilerServices;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Transport;

public sealed class SyncTransport(IMessageBus messageBus, string name = "sync") : ITransport
{
    private readonly IMessageBus _messageBus = messageBus ?? throw new ArgumentNullException(nameof(messageBus));

    public string Name { get; } = !string.IsNullOrWhiteSpace(name)
        ? name
        : throw new ArgumentException("Transport name cannot be empty.", nameof(name));

    public Task<Envelope> SendAsync(Envelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return _messageBus.DispatchEnvelopeAsync(envelope.With(new ReceivedStamp(Name)), cancellationToken: cancellationToken);
    }

    public async IAsyncEnumerable<Envelope> GetAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        yield break;
    }

    public Task AckAsync(Envelope envelope, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task RejectAsync(Envelope envelope, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}