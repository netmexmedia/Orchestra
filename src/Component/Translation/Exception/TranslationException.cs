namespace Orchestra.Component.Translation.Exception;

public class TranslationException : System.Exception, ITranslationException
{
    public TranslationException(string message)
        : base(message)
    {
    }

    public TranslationException(string message, System.Exception? innerException)
        : base(message, innerException)
    {
    }
}