using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class NullTransport(TimeProvider? timeProvider = null) : AbstractTransport(timeProvider)
{
    protected override Task DoSendAsync(SentMessage message, CancellationToken cancellationToken)
    {
        message.AppendDebug($"[null] Discarded message {message.MessageId} to {string.Join(", ", message.Envelope.Recipients.Select(r => r.Email))}\n");
        return Task.CompletedTask;
    }

    public override string ToString() => "null://";
}