namespace Orchestra.Component.Translation.Exception;

public class InvalidArgumentException : TranslationException
{
    public InvalidArgumentException(string message)
        : base(message)
    {
    }

    public InvalidArgumentException(string message, System.Exception? innerException)
        : base(message, innerException)
    {
    }
}