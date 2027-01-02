using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class SmtpTransport : AbstractTransport
{
    public string Host { get; }
    public int Port { get; }
    public bool UseTls { get; }
    public string? Username { get; }
    public string? Password { get; }
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    public SmtpTransport(
        string host = "localhost",
        int port = 0,
        bool? tls = null,
        string? username = null,
        string? password = null,
        TimeProvider? timeProvider = null)
        : base(timeProvider)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new ArgumentException("SMTP host cannot be empty.", nameof(host));
        }

        Host = host.Trim();
        UseTls = tls ?? port is MailerConstants.ImplicitTlsSmtpPort;
        Port = port > 0
            ? port
            : (UseTls ? MailerConstants.ImplicitTlsSmtpPort : MailerConstants.PlainSmtpPort);
        Username = username;
        Password = password;
    }

    protected override async Task DoSendAsync(SentMessage message, CancellationToken cancellationToken)
    {
        var email = message.OriginalMessage;
        var envelope = message.Envelope;

        message.AppendDebug($"[smtp] Connecting to {Host}:{Port} (tls={UseTls})\n");

        using var client = new SmtpClient(Host, Port)
        {
            EnableSsl = UseTls,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = (int)Math.Clamp(Timeout.TotalMilliseconds, 1, int.MaxValue)
        };

        if (!string.IsNullOrEmpty(Username))
        {
            client.Credentials = new NetworkCredential(Username, Password ?? string.Empty);
        }

        using var mailMessage = BuildMailMessage(email, envelope, message.MessageId);

        try
        {
            message.AppendDebug($"[smtp] MAIL FROM:<{envelope.Sender.Email}>\n");
            foreach (var recipient in envelope.Recipients)
            {
                message.AppendDebug($"[smtp] RCPT TO:<{recipient.Email}>\n");
            }

            await client.SendMailAsync(mailMessage, cancellationToken).ConfigureAwait(false);
            message.AppendDebug($"[smtp] 250 OK (Message-ID: {message.MessageId})\n");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            message.AppendDebug($"[smtp] ERROR: {ex.Message}\n");
            throw new TransportException(
                $"Failed to send email via \"{Host}:{Port}\": {ex.Message}",
                ex,
                message.Debug);
        }
    }

    public static MailMessage BuildMailMessage(Email email, Envelope envelope, string messageId)
    {
        var primaryFrom = email.FromAddresses.Count > 0 ? email.FromAddresses[0] : envelope.Sender;
        var mailMessage = new MailMessage
        {
            From = ToMailAddress(primaryFrom),
            Sender = ToMailAddress(envelope.Sender),
            Subject = email.SubjectLine,
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            HeadersEncoding = Encoding.UTF8,
            Priority = email.PriorityLevel switch
            {
                EmailPriority.Highest or EmailPriority.High => MailPriority.High,
                EmailPriority.Low or EmailPriority.Lowest => MailPriority.Low,
                _ => MailPriority.Normal
            }
        };

        foreach (var to in email.ToRecipientAddresses)
        {
            mailMessage.To.Add(ToMailAddress(to));
        }

        foreach (var cc in email.CcAddresses)
        {
            mailMessage.CC.Add(ToMailAddress(cc));
        }

        // Add any envelope-only recipients (such as Bcc or overridden envelope recipients)
        // via Bcc so they receive RCPT TO without exposing addresses in To/Cc headers.
        var visibleAddresses = new HashSet<Address>(email.ToRecipientAddresses.Concat(email.CcAddresses));
        foreach (var recipient in envelope.Recipients)
        {
            if (!visibleAddresses.Contains(recipient))
            {
                mailMessage.Bcc.Add(ToMailAddress(recipient));
            }
        }

        foreach (var replyTo in email.ReplyToAddresses)
        {
            mailMessage.ReplyToList.Add(ToMailAddress(replyTo));
        }

        if (email.TextBody is not null && email.HtmlBody is not null)
        {
            mailMessage.Body = email.TextBody;
            mailMessage.IsBodyHtml = false;

            var textView = AlternateView.CreateAlternateViewFromString(email.TextBody, Encoding.UTF8, MediaTypeNames.Text.Plain);
            var htmlView = AlternateView.CreateAlternateViewFromString(email.HtmlBody, Encoding.UTF8, MediaTypeNames.Text.Html);
            mailMessage.AlternateViews.Add(textView);
            mailMessage.AlternateViews.Add(htmlView);
        }
        else if (email.HtmlBody is not null)
        {
            mailMessage.Body = email.HtmlBody;
            mailMessage.IsBodyHtml = true;
        }
        else
        {
            mailMessage.Body = email.TextBody ?? string.Empty;
            mailMessage.IsBodyHtml = false;
        }

        foreach (var attachment in email.Attachments)
        {
            var stream = new MemoryStream(attachment.Content, writable: false);
            var mailAttachment = new Attachment(stream, attachment.FileName, attachment.ContentType);
            if (attachment.IsInline)
            {
                mailAttachment.ContentDisposition!.Inline = true;
                mailAttachment.ContentDisposition.DispositionType = DispositionTypeNames.Inline;
            }

            if (!string.IsNullOrWhiteSpace(attachment.ContentId))
            {
                mailAttachment.ContentId = attachment.ContentId;
            }

            mailMessage.Attachments.Add(mailAttachment);
        }

        mailMessage.Headers["Message-ID"] = messageId.StartsWith('<') ? messageId : $"<{messageId}>";
        foreach (var (name, value) in email.Headers)
        {
            mailMessage.Headers[name] = value;
        }

        return mailMessage;
    }

    private static MailAddress ToMailAddress(Address address) =>
        string.IsNullOrEmpty(address.Name)
            ? new MailAddress(address.Email)
            : new MailAddress(address.Email, address.Name, Encoding.UTF8);

    public override string ToString() =>
        $"{(UseTls ? MailerConstants.SmtpsScheme : MailerConstants.SmtpScheme)}://{Host}:{Port}";
}
