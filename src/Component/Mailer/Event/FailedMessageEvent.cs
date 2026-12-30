using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Event;

public sealed class FailedMessageEvent(Email message, System.Exception error, bool queued = false) : Contracts.EventDispatcher.Event
{
    public Email Message { get; } = message ?? throw new ArgumentNullException(nameof(message));
    public System.Exception Error { get; } = error ?? throw new ArgumentNullException(nameof(error));
    public bool IsQueued { get; } = queued;
    public bool CanRetry { get; set; }
}