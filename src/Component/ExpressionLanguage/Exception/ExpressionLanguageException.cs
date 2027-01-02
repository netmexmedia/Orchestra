namespace Orchestra.Component.ExpressionLanguage.Exception;

public class ExpressionLanguageException : System.Exception, IExpressionLanguageException
{
    public ExpressionLanguageException(string message)
        : base(message)
    {
    }

    public ExpressionLanguageException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}