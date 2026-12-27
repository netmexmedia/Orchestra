using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Transport;

public interface IFailedMessageTransport
{
    Task<string> SendAsync(Envelope envelope, System.Exception exception, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FailedMessageEntry>> AllAsync(CancellationToken cancellationToken = default);
    Task<FailedMessageEntry?> FindAsync(string id, CancellationToken cancellationToken = default);
    Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
}