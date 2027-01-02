using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Event;

public sealed class MessageEvent(Email message, Envelope? envelope = null, bool queued = false) : Contracts.EventDispatcher.Event
{
    public Email Message { get; set; } = message ?? throw new ArgumentNullException(nameof(message));
    public Envelope? Envelope { get; set; } = envelope;
    public bool IsQueued { get; } = queued;
    public bool IsRejected { get; private set; }
    public string? RejectionReason { get; private set; }

    public void Reject(string? reason = null)
    {
        IsRejected = true;
        RejectionReason = reason;
    }
}