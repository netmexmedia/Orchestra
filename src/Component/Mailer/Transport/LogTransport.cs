using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class LogTransport(Action<string>? logger = null, TimeProvider? timeProvider = null)
    : AbstractTransport(timeProvider)
{
    private readonly Action<string> _logger = logger ?? Console.WriteLine;

    protected override Task DoSendAsync(SentMessage message, CancellationToken cancellationToken)
    {
        var email = message.OriginalMessage;
        var recipients = string.Join(", ", message.Envelope.Recipients.Select(r => r.Email));
        var entry = $"[Mailer] To: {recipients} | Subject: {email.SubjectLine} | Body: {email.TextBody ?? email.HtmlBody}";
        _logger(entry);
        message.AppendDebug(entry + "\n");
        return Task.CompletedTask;
    }

    public override string ToString() => "log://";
}