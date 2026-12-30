using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Exception;

public sealed class HandlerFailedException : AggregateException, IMessengerException
{
    public Envelope Envelope { get; }

    public HandlerFailedException(Envelope envelope, IEnumerable<System.Exception> exceptions)
        : base(BuildMessage(envelope, exceptions), exceptions)
    {
        Envelope = envelope ?? throw new ArgumentNullException(nameof(envelope));
    }

    private static string BuildMessage(Envelope envelope, IEnumerable<System.Exception> exceptions)
    {
        var list = exceptions.ToList();
        var msgType = envelope?.Message.GetType().FullName ?? "Unknown";
        if (list.Count == 1)
            return $"Handling \"{msgType}\" failed: {list[0].Message}";

        return $"Handling \"{msgType}\" failed with {list.Count} errors: {string.Join("; ", list.Select(e => e.Message))}";
    }
}