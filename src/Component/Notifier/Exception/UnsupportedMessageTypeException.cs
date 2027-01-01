using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Exception;

public class UnsupportedMessageTypeException(IMessage message)
    : LogicException($"Message of type \"{message.GetType().Name}\" is not supported.")
{
    public IMessage RejectedMessage { get; } = message;
}