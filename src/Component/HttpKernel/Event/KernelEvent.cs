using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Event;

public abstract class KernelEvent(Request request) : EventDispatcher.Event
{
    public Request Request { get; } = request;
}