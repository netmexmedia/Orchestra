using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Event;

public class SentMessageEvent(SentMessage message) : Orchestra.Contracts.EventDispatcher.Event
{
    public SentMessage Message { get; } = message ?? throw new ArgumentNullException(nameof(message));
}