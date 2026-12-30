using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Transport;

public interface IReceiver
{
    IAsyncEnumerable<Envelope> GetAsync(CancellationToken cancellationToken = default);
    Task AckAsync(Envelope envelope, CancellationToken cancellationToken = default);
    Task RejectAsync(Envelope envelope, CancellationToken cancellationToken = default);
}