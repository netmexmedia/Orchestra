namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record HandledStamp(object? Result, string HandlerName) : IStamp
{
    public static HandledStamp FromCallable(Delegate handler, object? result = null)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var declaringType = handler.Method.DeclaringType?.Name;
        var name = declaringType is not null
            ? $"{declaringType}.{handler.Method.Name}"
            : handler.Method.Name;
        return new HandledStamp(result, name);
    }
}