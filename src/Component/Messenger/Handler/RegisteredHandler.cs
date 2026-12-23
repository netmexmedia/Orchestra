namespace Orchestra.Component.Messenger.Handler;

public record RegisteredHandler(
    Type MessageType,
    Func<object, CancellationToken, Task> Callback,
    int Priority = 0,
    bool IsAsync = false
);