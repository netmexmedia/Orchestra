using Orchestra.Component.ExpressionLanguage.Exception;

namespace Orchestra.Component.ExpressionLanguage;

public sealed class TokenStream
{
    private readonly IReadOnlyList<Token> _tokens;
    private int _position;

    public string Expression { get; }
    public Token Current => _tokens[_position];
    public bool IsEof => Current.Type == TokenType.Eof;

    public TokenStream(IReadOnlyList<Token> tokens, string expression)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(expression);
        if (tokens.Count == 0 || tokens[^1].Type != TokenType.Eof)
            throw new ArgumentException("Token stream must end with an EOF token.", nameof(tokens));

        _tokens = tokens;
        Expression = expression;
    }

    public Token Next()
    {
        if (_position + 1 >= _tokens.Count)
            throw new SyntaxErrorException(Expression, "Unexpected end of expression", Current.Cursor);

        return _tokens[++_position];
    }

    public Token Expect(TokenType type, string? value = null, string? message = null)
    {
        var token = Current;
        if (!token.Test(type, value))
        {
            var expected = value is not null ? $"{type} \"{value}\"" : type.ToString();
            var detail = message is not null ? $"{message}. " : string.Empty;
            throw new SyntaxErrorException(
                Expression,
                $"{detail}Unexpected token \"{token.Value}\" of value \"{token.Type}\" ({expected} expected)",
                token.Cursor);
        }

        Next();
        return token;
    }

    public Token Peek(int offset = 1)
    {
        var idx = _position + offset;
        return idx < _tokens.Count ? _tokens[idx] : _tokens[^1];
    }
}