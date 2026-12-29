using System.Globalization;
using System.Text;
using Orchestra.Component.ExpressionLanguage.Exception;

namespace Orchestra.Component.ExpressionLanguage;

public sealed class Lexer
{
    private static readonly string[] MultiCharOperators =
    [
        "not in",
        "starts with",
        "ends with",
        "===",
        "!==",
        "**",
        "==",
        "!=",
        "<=",
        ">=",
        "&&",
        "||",
        "..",
        "??",
        "?."
    ];

    private static readonly HashSet<string> WordOperators = new(StringComparer.Ordinal)
    {
        "not",
        "and",
        "or",
        "xor",
        "in",
        "matches",
        "contains"
    };

    private static readonly HashSet<char> SingleCharOperators =
    [
        '+', '-', '*', '/', '%', '=', '!', '<', '>', '&', '|', '^', '~'
    ];

    private static readonly HashSet<char> PunctuationChars =
    [
        '(', ')', '[', ']', '{', '}', ',', '.', ':', '?'
    ];

    public TokenStream Tokenize(string expression)
    {
        ArgumentNullException.ThrowIfNull(expression);

        var tokens = new List<Token>();
        var cursor = 0;
        var length = expression.Length;

        while (cursor < length)
        {
            var ch = expression[cursor];

            if (char.IsWhiteSpace(ch))
            {
                cursor++;
                continue;
            }

            // Numbers (integer, decimal, scientific notation, hex 0x...)
            if (char.IsDigit(ch))
            {
                tokens.Add(ReadNumber(expression, ref cursor));
                continue;
            }

            // Strings ('...' or "...")
            if (ch is '\'' or '"')
            {
                tokens.Add(ReadString(expression, ref cursor));
                continue;
            }

            // Multi-character operators (must precede single-char and word checks)
            var matchedMulti = TryMatchMultiCharOperator(expression, cursor);
            if (matchedMulti is not null)
            {
                tokens.Add(new Token(TokenType.Operator, matchedMulti, cursor));
                cursor += matchedMulti.Length;
                continue;
            }

            // Punctuation: '(', ')', '[', ']', '{', '}', ',', '.', ':', '?'
            if (PunctuationChars.Contains(ch))
            {
                tokens.Add(new Token(TokenType.Punctuation, ch.ToString(), cursor));
                cursor++;
                continue;
            }

            // Single-character operators
            if (SingleCharOperators.Contains(ch))
            {
                tokens.Add(new Token(TokenType.Operator, ch.ToString(), cursor));
                cursor++;
                continue;
            }

            // Identifiers & word operators
            if (IsIdentifierStart(ch))
            {
                var start = cursor;
                while (cursor < length && IsIdentifierPart(expression[cursor]))
                    cursor++;

                var ident = expression[start..cursor];
                if (WordOperators.Contains(ident))
                    tokens.Add(new Token(TokenType.Operator, ident, start));
                else
                    tokens.Add(new Token(TokenType.Name, ident, start));
                continue;
            }

            throw new SyntaxErrorException(expression, $"Unexpected character \"{ch}\"", cursor);
        }

        tokens.Add(new Token(TokenType.Eof, null, cursor));
        return new TokenStream(tokens, expression);
    }

    private static string? TryMatchMultiCharOperator(string expression, int cursor)
    {
        foreach (var op in MultiCharOperators)
        {
            if (cursor + op.Length > expression.Length)
                continue;

            if (!expression.AsSpan(cursor, op.Length).SequenceEqual(op.AsSpan()))
                continue;

            // Ensure word-based multi-char operators ("not in", "starts with", "ends with") have word boundaries
            if (char.IsLetter(op[0]))
            {
                if (cursor > 0 && IsIdentifierPart(expression[cursor - 1]))
                    continue;
                var after = cursor + op.Length;
                if (after < expression.Length && IsIdentifierPart(expression[after]))
                    continue;
            }

            return op;
        }

        return null;
    }

    private static Token ReadNumber(string expression, ref int cursor)
    {
        var start = cursor;
        var length = expression.Length;

        if (expression[cursor] == '0' && cursor + 2 < length && (expression[cursor + 1] is 'x' or 'X'))
        {
            cursor += 2;
            var hexStart = cursor;
            while (cursor < length && Uri.IsHexDigit(expression[cursor]))
                cursor++;

            if (cursor == hexStart)
                throw new SyntaxErrorException(expression, "Invalid hexadecimal literal", start);

            var hexSlice = expression[hexStart..cursor];
            if (!long.TryParse(hexSlice, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hexVal))
                throw new SyntaxErrorException(expression, $"Hexadecimal literal \"{expression[start..cursor]}\" is out of range", start);

            return new Token(TokenType.Number, (decimal)hexVal, start);
        }

        while (cursor < length && char.IsDigit(expression[cursor]))
            cursor++;

        // Decimal fraction only if followed by a digit (so `1..5` lexes `1`, `..`, `5`)
        if (cursor + 1 < length && expression[cursor] == '.' && char.IsDigit(expression[cursor + 1]))
        {
            cursor++;
            while (cursor < length && char.IsDigit(expression[cursor]))
                cursor++;
        }

        // Optional exponent (e.g. 1e5, 2.5E-3)
        if (cursor < length && (expression[cursor] is 'e' or 'E'))
        {
            var expPos = cursor;
            cursor++;
            if (cursor < length && (expression[cursor] is '+' or '-'))
                cursor++;

            var digitsStart = cursor;
            while (cursor < length && char.IsDigit(expression[cursor]))
                cursor++;

            if (cursor == digitsStart)
                throw new SyntaxErrorException(expression, $"Malformed scientific notation in \"{expression[start..cursor]}\"", expPos);
        }

        var slice = expression[start..cursor];
        if (!decimal.TryParse(slice, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            throw new SyntaxErrorException(expression, $"Invalid numeric literal \"{slice}\"", start);

        return new Token(TokenType.Number, number, start);
    }

    private static Token ReadString(string expression, ref int cursor)
    {
        var start = cursor;
        var quote = expression[cursor++];
        var sb = new StringBuilder();

        while (cursor < expression.Length)
        {
            var ch = expression[cursor++];
            if (ch == quote)
                return new Token(TokenType.String, sb.ToString(), start);

            if (ch == '\\')
            {
                if (cursor >= expression.Length)
                    throw new SyntaxErrorException(expression, "Unterminated escape sequence in string literal", start);

                var esc = expression[cursor++];
                sb.Append(esc switch
                {
                    '\'' => '\'',
                    '"' => '"',
                    '\\' => '\\',
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    '0' => '\0',
                    _ => esc
                });
                continue;
            }

            sb.Append(ch);
        }

        throw new SyntaxErrorException(expression, "Unterminated string literal", start);
    }

    private static bool IsIdentifierStart(char ch)
        => char.IsLetter(ch) || ch == '_' || ch == '$';

    private static bool IsIdentifierPart(char ch)
        => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$';
}
