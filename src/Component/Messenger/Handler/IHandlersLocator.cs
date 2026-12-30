using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Handler;

public interface IHandlersLocator
{
    IReadOnlyList<RegisteredHandler> GetHandlers(Envelope envelope);
}