using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Event;

public sealed class SentMessageEvent(SentMessage message, bool queued = false) : Contracts.EventDispatcher.Event
{
    public SentMessage Message { get; } = message ?? throw new ArgumentNullException(nameof(message));
    public bool IsQueued { get; } = queued;
}