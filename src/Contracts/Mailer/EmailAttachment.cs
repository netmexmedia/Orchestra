namespace Orchestra.Contracts.Mailer;

public sealed class EmailAttachment
{
    public byte[] Content { get; }
    public string FileName { get; }
    public string ContentType { get; }
    public bool IsInline { get; }
    public string? ContentId { get; }

    public EmailAttachment(
        byte[] content,
        string fileName,
        string contentType = "application/octet-stream",
        bool isInline = false,
        string? contentId = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("Attachment file name cannot be empty.", nameof(fileName));
        }

        Content = content;
        FileName = fileName;
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType;
        IsInline = isInline;
        ContentId = contentId;
    }

    public static EmailAttachment FromPath(
        string path,
        string? fileName = null,
        string? contentType = null,
        bool isInline = false,
        string? contentId = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Attachment file path cannot be empty.", nameof(path));
        }

        var bytes = File.ReadAllBytes(path);
        var resolvedName = string.IsNullOrWhiteSpace(fileName) ? Path.GetFileName(path) : fileName;
        return new EmailAttachment(bytes, resolvedName, contentType ?? "application/octet-stream", isInline, contentId);
    }
}