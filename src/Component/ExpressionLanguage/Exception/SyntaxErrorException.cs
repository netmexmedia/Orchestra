namespace Orchestra.Component.ExpressionLanguage.Exception;

public class SyntaxErrorException : InvalidOperationException, IExpressionLanguageException
{
    public string Expression { get; }

    public SyntaxErrorException(string expression, string message)
        : base(message)
    {
        Expression = expression;
    }

    public SyntaxErrorException(string expression, string message, System.Exception innerException)
        : base(message, innerException)
    {
        Expression = expression;
    }
}