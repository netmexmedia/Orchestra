using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Event;

public class MessageEvent(IMessage message) : Orchestra.Contracts.EventDispatcher.Event
{
    public IMessage Message { get; } = message ?? throw new ArgumentNullException(nameof(message));
    public bool IsRejected { get; set; }
}