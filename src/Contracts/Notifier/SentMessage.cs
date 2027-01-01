namespace Orchestra.Contracts.Notifier;

public class SentMessage
{
    public SentMessage(IMessage originalMessage, string transport, string? messageId = null)
    {
        ArgumentNullException.ThrowIfNull(originalMessage);
        ArgumentException.ThrowIfNullOrWhiteSpace(transport);
        OriginalMessage = originalMessage;
        Transport = transport;
        MessageId = messageId;
    }

    public IMessage OriginalMessage { get; }
    public string Transport { get; }
    public string? MessageId { get; set; }
}