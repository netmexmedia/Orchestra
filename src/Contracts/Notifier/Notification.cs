namespace Orchestra.Contracts.Notifier;

public class Notification(string subject, params string[] channels)
{
    public string Subject { get; } = subject;
    public string Content { get; private set; } = string.Empty;
    public string Importance { get; private set; } = "medium";
    public IReadOnlyList<string> Channels { get; } = channels.Length > 0 ? channels : ["email"];

    public Notification WithContent(string content)
    {
        Content = content;
        return this;
    }

    public Notification WithImportance(string importance)
    {
        Importance = importance;
        return this;
    }
}