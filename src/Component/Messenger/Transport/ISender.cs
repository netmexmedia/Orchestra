using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Transport;

public interface ISender
{
    Task<Envelope> SendAsync(Envelope envelope, CancellationToken cancellationToken = default);
}