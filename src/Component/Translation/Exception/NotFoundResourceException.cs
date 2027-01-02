namespace Orchestra.Component.Translation.Exception;

public class NotFoundResourceException : TranslationException
{
    public string? ResourcePath { get; }

    public NotFoundResourceException(string message)
        : base(message)
    {
    }

    public NotFoundResourceException(string resourcePath, string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
        ResourcePath = resourcePath;
    }
}