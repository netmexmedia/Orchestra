namespace Orchestra.Component.EventDispatcher;

public interface IEventSubscriber
{
    IEnumerable<EventSubscription> GetSubscribedEvents();
}