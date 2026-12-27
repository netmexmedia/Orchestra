using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer;

public class DsnMailer(string dsn = MailerConstants.DefaultDsn, Action<string>? logger = null) : IMailer
{
    private readonly ConcurrentQueue<Email> _sentEmails = new();

    public DsnMailer(string dsn = MailerConstants.DefaultDsn)
        : this(dsn, null)
    {
    }

    public IReadOnlyList<Email> SentEmails => [.. _sentEmails];

    public async Task SendAsync(Email email, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        if (string.IsNullOrWhiteSpace(dsn) || dsn.StartsWith(MailerConstants.NullSchemePrefix, StringComparison.OrdinalIgnoreCase))
        {
            _sentEmails.Enqueue(email);
            return;
        }

        if (dsn.StartsWith(MailerConstants.LogSchemePrefix, StringComparison.OrdinalIgnoreCase))
        {
            var entry = $"[Mailer] To: {string.Join(", ", email.ToAddresses)} | Subject: {email.SubjectLine} | Body: {email.TextBody ?? email.HtmlBody}";
            (logger ?? Console.WriteLine)(entry);
            _sentEmails.Enqueue(email);
            return;
        }

        if (!Uri.TryCreate(dsn, UriKind.Absolute, out var uri) ||
            (!uri.Scheme.Equals(MailerConstants.SmtpScheme, StringComparison.OrdinalIgnoreCase) &&
             !uri.Scheme.Equals(MailerConstants.SmtpsScheme, StringComparison.OrdinalIgnoreCase)))
        {
            throw new UnsupportedSchemeException(dsn);
        }

        var port = uri.Port > 0 ? uri.Port : MailerConstants.DefaultSmtpPort;
        using var client = new SmtpClient(uri.Host, port)
        {
            EnableSsl = uri.Scheme.Equals(MailerConstants.SmtpsScheme, StringComparison.OrdinalIgnoreCase) ||
                        port is MailerConstants.DefaultSmtpPort or MailerConstants.ImplicitTlsSmtpPort
        };

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var parts = uri.UserInfo.Split(':', 2);
            client.Credentials = new NetworkCredential(
                Uri.UnescapeDataString(parts[0]),
                parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty);
        }

        using var message = new MailMessage
        {
            From = new MailAddress(email.FromAddress),
            Subject = email.SubjectLine,
            Body = email.HtmlBody ?? email.TextBody ?? string.Empty,
            IsBodyHtml = email.HtmlBody is not null
        };

        foreach (var to in email.ToAddresses)
            message.To.Add(to);

        try
        {
            await client.SendMailAsync(message, cancellationToken);
            _sentEmails.Enqueue(email);
        }
        catch (SmtpException ex)
        {
            throw new TransportException($"Failed to send email via \"{uri.Host}:{port}\": {ex.Message}", ex);
        }
    }
}
