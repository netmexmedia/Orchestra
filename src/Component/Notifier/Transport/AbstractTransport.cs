using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Notifier.Transport;

public abstract class AbstractTransport : ITransport, IResettable
{
    public abstract string Name { get; }

    public abstract bool Supports(IMessage message);

    public async Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (!Supports(message))
            throw new UnsupportedMessageTypeException(message);

        return await DoSendAsync(message, cancellationToken);
    }

    protected abstract Task<SentMessage?> DoSendAsync(IMessage message, CancellationToken cancellationToken);

    public virtual void Reset()
    {
    }

    public override string ToString() => Name;
}