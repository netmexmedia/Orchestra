namespace Orchestra.Component.ExpressionLanguage.Exception;

public class SyntaxErrorException : ExpressionLanguageException
{
    public string Expression { get; }
    public int Cursor { get; }

    public SyntaxErrorException(string expression, string message, int cursor = -1)
        : base(FormatMessage(message, cursor, expression))
    {
        Expression = expression;
        Cursor = cursor;
    }

    public SyntaxErrorException(string expression, string message, System.Exception innerException, int cursor = -1)
        : base(FormatMessage(message, cursor, expression), innerException)
    {
        Expression = expression;
        Cursor = cursor;
    }

    private static string FormatMessage(string message, int cursor, string expression)
    {
        if (cursor < 0)
            return message;

        var clamped = Math.Clamp(cursor, 0, expression.Length);
        var start = Math.Max(0, clamped - 20);
        var length = Math.Min(expression.Length - start, 40);
        var snippet = expression.Substring(start, length);
        return $"{message} around position {cursor} for expression `{expression}` (near `{snippet}`).";
    }
}