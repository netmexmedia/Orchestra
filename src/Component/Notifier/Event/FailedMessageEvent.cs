using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Event;

public class FailedMessageEvent(IMessage message, System.Exception error) : Orchestra.Contracts.EventDispatcher.Event
{
    public IMessage Message { get; } = message ?? throw new ArgumentNullException(nameof(message));
    public System.Exception Error { get; } = error ?? throw new ArgumentNullException(nameof(error));
}