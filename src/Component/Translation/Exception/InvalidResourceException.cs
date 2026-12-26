namespace Orchestra.Component.Translation.Exception;

public class InvalidResourceException : InvalidOperationException, ITranslationException
{
    public string ResourcePath { get; }

    public InvalidResourceException(string resourcePath, string message, System.Exception innerException)
        : base(message, innerException)
    {
        ResourcePath = resourcePath;
    }
}