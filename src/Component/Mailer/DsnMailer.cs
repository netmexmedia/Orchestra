using System.Net;
using System.Net.Mail;
using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer;

public class DsnMailer(string dsn = "log://default") : IMailer
{
    public async Task SendAsync(Email email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dsn) || dsn.StartsWith("null://", StringComparison.OrdinalIgnoreCase))
            return;

        if (dsn.StartsWith("log://", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine($"[Mailer] To: {string.Join(", ", email.ToAddresses)} | Subject: {email.SubjectLine} | Body: {email.TextBody ?? email.HtmlBody}");
            return;
        }

        if (!Uri.TryCreate(dsn, UriKind.Absolute, out var uri) || !uri.Scheme.Equals("smtp", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unsupported MAILER_DSN scheme: \"{dsn}\".");

        var port = uri.Port > 0 ? uri.Port : 587;
        using var client = new SmtpClient(uri.Host, port)
        {
            EnableSsl = port is 587 or 465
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

        await client.SendMailAsync(message, cancellationToken);
    }
}