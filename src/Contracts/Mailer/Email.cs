namespace Orchestra.Contracts.Mailer;

public class Email
{
    public string FromAddress { get; private set; } = string.Empty;
    public List<string> ToAddresses { get; } = [];
    public string SubjectLine { get; private set; } = string.Empty;
    public string? TextBody { get; private set; }
    public string? HtmlBody { get; private set; }

    public Email From(string address)
    {
        FromAddress = address;
        return this;
    }

    public Email To(params string[] addresses)
    {
        ToAddresses.AddRange(addresses);
        return this;
    }

    public Email Subject(string subject)
    {
        SubjectLine = subject;
        return this;
    }

    public Email Text(string text)
    {
        TextBody = text;
        return this;
    }

    public Email Html(string html)
    {
        HtmlBody = html;
        return this;
    }
}