namespace Orchestra.Contracts.Mailer;

public sealed class SentMessage(
    Email originalMessage,
    Envelope envelope,
    string? messageId = null,
    string debug = "")
{
    public Email OriginalMessage { get; } = originalMessage ?? throw new ArgumentNullException(nameof(originalMessage));
    public Envelope Envelope { get; } = envelope ?? throw new ArgumentNullException(nameof(envelope));
    public string MessageId { get; } = string.IsNullOrWhiteSpace(messageId)
        ? $"{Guid.NewGuid():N}@orchestra.mailer"
        : messageId;
    public string Debug { get; private set; } = debug ?? string.Empty;

    public void AppendDebug(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            Debug += text;
        }
    }
}