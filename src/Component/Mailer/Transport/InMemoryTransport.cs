using System.Collections.Concurrent;
using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class InMemoryTransport(TimeProvider? timeProvider = null) : AbstractTransport(timeProvider)
{
    private readonly ConcurrentQueue<SentMessage> _sentMessages = new();

    public IReadOnlyList<SentMessage> SentMessages => [.. _sentMessages];
    public IReadOnlyList<Email> SentEmails => [.. _sentMessages.Select(m => m.OriginalMessage)];

    protected override Task DoSendAsync(SentMessage message, CancellationToken cancellationToken)
    {
        message.AppendDebug($"[memory] Recorded message {message.MessageId}\n");
        _sentMessages.Enqueue(message);
        return Task.CompletedTask;
    }

    public void Clear()
    {
        while (_sentMessages.TryDequeue(out _))
        {
        }
    }

    public override void Reset()
    {
        base.Reset();
        Clear();
    }

    public override string ToString() => "memory://";
}