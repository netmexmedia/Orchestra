using System.Text;

namespace Orchestra.Contracts.Mailer;

public class Email
{
    private readonly List<Address> _from = [];
    private readonly List<Address> _to = [];
    private readonly List<Address> _cc = [];
    private readonly List<Address> _bcc = [];
    private readonly List<Address> _replyTo = [];
    private readonly List<EmailAttachment> _attachments = [];
    private readonly Dictionary<string, string> _headers = new(StringComparer.OrdinalIgnoreCase);

    public string FromAddress => _from.Count > 0 ? _from[0].Email : string.Empty;
    public IReadOnlyList<Address> FromAddresses => _from;
    public Address? SenderAddress { get; private set; }
    public Address? ReturnPathAddress { get; private set; }

    public IReadOnlyList<string> ToAddresses => [.. _to.Select(a => a.Email)];
    public IReadOnlyList<Address> ToRecipientAddresses => _to;
    public IReadOnlyList<Address> CcAddresses => _cc;
    public IReadOnlyList<Address> BccAddresses => _bcc;
    public IReadOnlyList<Address> ReplyToAddresses => _replyTo;

    public string SubjectLine { get; private set; } = string.Empty;
    public string? TextBody { get; private set; }
    public string? HtmlBody { get; private set; }
    public EmailPriority PriorityLevel { get; private set; } = EmailPriority.Normal;
    public IReadOnlyList<EmailAttachment> Attachments => _attachments;
    public IReadOnlyDictionary<string, string> Headers => _headers;

    public Email From(params string[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _from.Clear();
        _from.AddRange(addresses.Select(Address.Create));
        return this;
    }

    public Email From(params Address[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _from.Clear();
        _from.AddRange(addresses);
        return this;
    }

    public Email AddFrom(params Address[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _from.AddRange(addresses);
        return this;
    }

    public Email Sender(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);
        SenderAddress = address;
        return this;
    }

    public Email ReturnPath(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);
        ReturnPathAddress = address;
        return this;
    }

    public Email To(params string[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _to.AddRange(addresses.Select(Address.Create));
        return this;
    }

    public Email To(params Address[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _to.AddRange(addresses);
        return this;
    }

    public Email Cc(params Address[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _cc.AddRange(addresses);
        return this;
    }

    public Email Bcc(params Address[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _bcc.AddRange(addresses);
        return this;
    }

    public Email ReplyTo(params Address[] addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        _replyTo.AddRange(addresses);
        return this;
    }

    public Email Subject(string subject)
    {
        SubjectLine = subject ?? string.Empty;
        return this;
    }

    public Email Text(string? text)
    {
        TextBody = text;
        return this;
    }

    public Email Html(string? html)
    {
        HtmlBody = html;
        return this;
    }

    public Email Priority(EmailPriority priority)
    {
        PriorityLevel = priority;
        return this;
    }

    public Email Attach(
        byte[] content,
        string fileName,
        string contentType = "application/octet-stream",
        bool isInline = false,
        string? contentId = null)
    {
        _attachments.Add(new EmailAttachment(content, fileName, contentType, isInline, contentId));
        return this;
    }

    public Email Attach(string content, string fileName, string contentType = "text/plain", Encoding? encoding = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var bytes = (encoding ?? Encoding.UTF8).GetBytes(content);
        _attachments.Add(new EmailAttachment(bytes, fileName, contentType));
        return this;
    }

    public Email AttachFromPath(
        string path,
        string? fileName = null,
        string? contentType = null,
        bool isInline = false,
        string? contentId = null)
    {
        _attachments.Add(EmailAttachment.FromPath(path, fileName, contentType, isInline, contentId));
        return this;
    }

    public Email AddHeader(string name, string value)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Header name cannot be empty.", nameof(name));
        }

        ArgumentNullException.ThrowIfNull(value);
        _headers[name.Trim()] = value;
        return this;
    }

    public Email Clone()
    {
        var copy = new Email()
            .From([.. _from])
            .To([.. _to])
            .Cc([.. _cc])
            .Bcc([.. _bcc])
            .ReplyTo([.. _replyTo])
            .Subject(SubjectLine)
            .Text(TextBody)
            .Html(HtmlBody)
            .Priority(PriorityLevel);

        if (SenderAddress is not null)
        {
            copy.Sender(SenderAddress);
        }

        if (ReturnPathAddress is not null)
        {
            copy.ReturnPath(ReturnPathAddress);
        }

        foreach (var attachment in _attachments)
        {
            copy._attachments.Add(new EmailAttachment(
                [.. attachment.Content],
                attachment.FileName,
                attachment.ContentType,
                attachment.IsInline,
                attachment.ContentId));
        }

        foreach (var (key, value) in _headers)
        {
            copy._headers[key] = value;
        }

        return copy;
    }
}
