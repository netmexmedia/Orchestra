namespace Orchestra.Component.ExpressionLanguage;

public sealed record Token(TokenType Type, object? Value, int Cursor)
{
    public bool Test(TokenType type, string? value = null)
        => Type == type && (value is null || Equals(Value?.ToString(), value));

    public override string ToString()
        => $"{Type}({Value ?? "null"}) at {Cursor}";
}