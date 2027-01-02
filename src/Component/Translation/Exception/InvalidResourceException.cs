namespace Orchestra.Component.Translation.Exception;

public class InvalidResourceException : TranslationException
{
    public string ResourcePath { get; }

    public InvalidResourceException(string resourcePath, string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
        ResourcePath = resourcePath;
    }
}