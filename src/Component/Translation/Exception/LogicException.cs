namespace Orchestra.Component.Translation.Exception;

public class LogicException : TranslationException
{
    public LogicException(string message)
        : base(message)
    {
    }

    public LogicException(string message, System.Exception? innerException)
        : base(message, innerException)
    {
    }
}