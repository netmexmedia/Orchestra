using System.Collections.Concurrent;
using Orchestra.Component.Mailer.Event;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Mailer.EventListener;

public sealed class MessageLoggerListener : IResettable
{
    private readonly ConcurrentQueue<SentMessage> _sent = new();
    private readonly ConcurrentQueue<FailedMessageEvent> _failed = new();

    public IReadOnlyList<SentMessage> SentMessages => [.. _sent];
    public IReadOnlyList<FailedMessageEvent> FailedMessages => [.. _failed];

    public void OnSentMessage(SentMessageEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        _sent.Enqueue(@event.Message);
    }

    public void OnFailedMessage(FailedMessageEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        _failed.Enqueue(@event);
    }

    public void Reset()
    {
        while (_sent.TryDequeue(out _))
        {
        }

        while (_failed.TryDequeue(out _))
        {
        }
    }
}