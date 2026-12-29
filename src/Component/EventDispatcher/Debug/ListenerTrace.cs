namespace Orchestra.Component.EventDispatcher.Debug;

public sealed record ListenerTrace(
    Type EventType,
    string ListenerName,
    int Priority,
    TimeSpan Duration,
    bool StoppedPropagation);