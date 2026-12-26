namespace Orchestra.Component.HttpFoundation.Exception;

public class FileUploadException : HttpFoundationException
{
    public string? FileName { get; }

    public FileUploadException(string message, string? fileName = null)
        : base(message)
    {
        FileName = fileName;
    }

    public FileUploadException(string message, System.Exception innerException, string? fileName = null)
        : base(message, innerException)
    {
        FileName = fileName;
    }
}