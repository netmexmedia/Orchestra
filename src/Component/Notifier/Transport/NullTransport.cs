using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public sealed class NullTransport : AbstractTransport
{
    public override string Name => "null://null";

    public override bool Supports(IMessage message) => true;

    protected override Task<SentMessage?> DoSendAsync(IMessage message, CancellationToken cancellationToken) =>
        Task.FromResult<SentMessage?>(new SentMessage(message, Name));
}