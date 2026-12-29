using Orchestra.Component.ExpressionLanguage.Exception;
using Orchestra.Component.ExpressionLanguage.Node;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage;

public sealed class Parser
{
    private enum Associativity
    {
        Left,
        Right
    }

    private readonly record struct OperatorInfo(int Precedence, Associativity Associativity);

    private static readonly Dictionary<string, OperatorInfo> UnaryOperators = new(StringComparer.Ordinal)
    {
        ["not"] = new(50, Associativity.Left),
        ["!"] = new(50, Associativity.Left),
        ["-"] = new(500, Associativity.Left),
        ["+"] = new(500, Associativity.Left),
        ["~"] = new(500, Associativity.Left)
    };

    private static readonly Dictionary<string, OperatorInfo> BinaryOperators = new(StringComparer.Ordinal)
    {
        ["or"] = new(10, Associativity.Left),
        ["||"] = new(10, Associativity.Left),
        ["xor"] = new(12, Associativity.Left),
        ["and"] = new(15, Associativity.Left),
        ["&&"] = new(15, Associativity.Left),
        ["|"] = new(16, Associativity.Left),
        ["^"] = new(17, Associativity.Left),
        ["&"] = new(18, Associativity.Left),
        ["=="] = new(20, Associativity.Left),
        ["==="] = new(20, Associativity.Left),
        ["!="] = new(20, Associativity.Left),
        ["!=="] = new(20, Associativity.Left),
        ["<"] = new(20, Associativity.Left),
        [">"] = new(20, Associativity.Left),
        [">="] = new(20, Associativity.Left),
        ["<="] = new(20, Associativity.Left),
        ["not in"] = new(20, Associativity.Left),
        ["in"] = new(20, Associativity.Left),
        ["matches"] = new(20, Associativity.Left),
        ["starts with"] = new(20, Associativity.Left),
        ["ends with"] = new(20, Associativity.Left),
        ["contains"] = new(20, Associativity.Left),
        [".."] = new(25, Associativity.Left),
        ["+"] = new(30, Associativity.Left),
        ["-"] = new(30, Associativity.Left),
        ["~"] = new(40, Associativity.Left),
        ["*"] = new(60, Associativity.Left),
        ["/"] = new(60, Associativity.Left),
        ["%"] = new(60, Associativity.Left),
        ["**"] = new(200, Associativity.Right)
    };

    private readonly IReadOnlyDictionary<string, ExpressionFunction> _functions;
    private TokenStream _stream = null!;
    private HashSet<string>? _allowedNames;

    public Parser(IReadOnlyDictionary<string, ExpressionFunction>? functions = null)
    {
        _functions = functions ?? new Dictionary<string, ExpressionFunction>(StringComparer.OrdinalIgnoreCase);
    }

    public Node.Node Parse(TokenStream stream, IEnumerable<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(stream);

        _stream = stream;
        _allowedNames = names is not null
            ? new HashSet<string>(names, StringComparer.OrdinalIgnoreCase)
            : null;

        var node = ParseExpression();

        if (!_stream.IsEof)
        {
            throw new SyntaxErrorException(
                _stream.Expression,
                $"Unexpected token \"{_stream.Current.Value}\" of value \"{_stream.Current.Type}\"",
                _stream.Current.Cursor);
        }

        return node;
    }

    private Node.Node ParseExpression(int precedence = 0)
    {
        var expr = GetPrimary();
        var token = _stream.Current;

        while (token.Type == TokenType.Operator
               && BinaryOperators.TryGetValue(token.Value?.ToString() ?? string.Empty, out var opInfo)
               && opInfo.Precedence >= precedence)
        {
            var op = token.Value!.ToString()!;
            _stream.Next();

            var nextPrecedence = opInfo.Associativity == Associativity.Left
                ? opInfo.Precedence + 1
                : opInfo.Precedence;

            var expr1 = ParseExpression(nextPrecedence);
            expr = new BinaryNode(op, expr, expr1);
            token = _stream.Current;
        }

        if (precedence == 0)
            expr = ParseConditionalExpression(expr);

        return expr;
    }

    private Node.Node ParseConditionalExpression(Node.Node expr)
    {
        while (_stream.Current.Test(TokenType.Operator, "??"))
        {
            _stream.Next();
            var right = ParseExpression();
            expr = new NullCoalesceNode(expr, right);
        }

        while (_stream.Current.Test(TokenType.Punctuation, "?"))
        {
            _stream.Next();
            Node.Node expr2;
            if (!_stream.Current.Test(TokenType.Punctuation, ":"))
            {
                expr2 = ParseExpression();
                if (_stream.Current.Test(TokenType.Punctuation, ":"))
                {
                    _stream.Next();
                    var expr3 = ParseExpression();
                    expr = new ConditionalNode(expr, expr2, expr3);
                }
                else
                {
                    expr = new ConditionalNode(expr, expr2, new ConstantNode(null));
                }
            }
            else
            {
                // Elvis operator `a ?: b`
                _stream.Next();
                var expr3 = ParseExpression();
                expr = new ConditionalNode(expr, expr, expr3);
            }
        }

        return expr;
    }

    private Node.Node GetPrimary()
    {
        var token = _stream.Current;

        if (token.Type == TokenType.Operator
            && UnaryOperators.TryGetValue(token.Value?.ToString() ?? string.Empty, out var opInfo))
        {
            var op = token.Value!.ToString()!;
            _stream.Next();
            var expr = ParseExpression(opInfo.Precedence);
            return ParsePostfixExpression(new UnaryNode(op, expr));
        }

        if (token.Test(TokenType.Punctuation, "("))
        {
            _stream.Next();
            var expr = ParseExpression();
            _stream.Expect(TokenType.Punctuation, ")", "An opened parenthesis is not properly closed");
            return ParsePostfixExpression(expr);
        }

        return ParsePrimaryExpression();
    }

    private Node.Node ParsePrimaryExpression()
    {
        var token = _stream.Current;

        switch (token.Type)
        {
            case TokenType.Name:
            {
                var name = token.Value!.ToString()!;
                _stream.Next();

                switch (name)
                {
                    case "true":
                    case "TRUE":
                        return new ConstantNode(true);
                    case "false":
                    case "FALSE":
                        return new ConstantNode(false);
                    case "null":
                    case "NULL":
                        return new ConstantNode(null);
                }

                if (_stream.Current.Test(TokenType.Punctuation, "("))
                {
                    if (!_functions.ContainsKey(name))
                    {
                        throw new SyntaxErrorException(
                            _stream.Expression,
                            $"The function \"{name}\" does not exist",
                            token.Cursor);
                    }

                    return ParsePostfixExpression(new FunctionNode(name, ParseArguments()));
                }

                if (_allowedNames is not null && !_allowedNames.Contains(name))
                {
                    throw new SyntaxErrorException(
                        _stream.Expression,
                        $"Variable \"{name}\" is not valid",
                        token.Cursor);
                }

                return ParsePostfixExpression(new NameNode(name));
            }

            case TokenType.Number:
            case TokenType.String:
                _stream.Next();
                return ParsePostfixExpression(new ConstantNode(token.Value));

            default:
                if (token.Test(TokenType.Punctuation, "["))
                    return ParsePostfixExpression(ParseArrayExpression());

                if (token.Test(TokenType.Punctuation, "{"))
                    return ParsePostfixExpression(ParseHashExpression());

                throw new SyntaxErrorException(
                    _stream.Expression,
                    $"Unexpected token \"{token.Value}\" of value \"{token.Type}\"",
                    token.Cursor);
        }
    }

    private Node.Node ParseArrayExpression()
    {
        _stream.Expect(TokenType.Punctuation, "[", "An array element was expected");
        var node = new ArrayNode();
        var first = true;

        while (!_stream.Current.Test(TokenType.Punctuation, "]"))
        {
            if (!first)
            {
                _stream.Expect(TokenType.Punctuation, ",", "An array element must be followed by a comma");
                if (_stream.Current.Test(TokenType.Punctuation, "]"))
                    break;
            }
            first = false;

            node.AddElement(ParseExpression());
        }

        _stream.Expect(TokenType.Punctuation, "]", "An opened array is not properly closed");
        return node;
    }

    private Node.Node ParseHashExpression()
    {
        _stream.Expect(TokenType.Punctuation, "{", "A hash element was expected");
        var node = new ArrayNode();
        var first = true;

        while (!_stream.Current.Test(TokenType.Punctuation, "}"))
        {
            if (!first)
            {
                _stream.Expect(TokenType.Punctuation, ",", "A hash value must be followed by a comma");
                if (_stream.Current.Test(TokenType.Punctuation, "}"))
                    break;
            }
            first = false;

            Node.Node key;
            if (_stream.Current.Type is TokenType.String or TokenType.Number)
            {
                key = new ConstantNode(_stream.Current.Value);
                _stream.Next();
            }
            else if (_stream.Current.Type == TokenType.Name)
            {
                key = new ConstantNode(_stream.Current.Value);
                _stream.Next();
            }
            else
            {
                throw new SyntaxErrorException(
                    _stream.Expression,
                    $"A hash key must be a quoted string, a number, or a name. Unexpected token \"{_stream.Current.Value}\" of value \"{_stream.Current.Type}\"",
                    _stream.Current.Cursor);
            }

            _stream.Expect(TokenType.Punctuation, ":", "A hash key must be followed by a colon (:)");
            var value = ParseExpression();
            node.AddElement(value, key);
        }

        _stream.Expect(TokenType.Punctuation, "}", "An opened hash is not properly closed");
        return node;
    }

    private Node.Node ParsePostfixExpression(Node.Node node)
    {
        var token = _stream.Current;

        while (token.Type is TokenType.Punctuation or TokenType.Operator)
        {
            var isNullSafe = token.Test(TokenType.Operator, "?.");
            if (token.Test(TokenType.Punctuation, ".") || isNullSafe)
            {
                _stream.Next();
                token = _stream.Current;
                if (token.Type != TokenType.Name)
                {
                    throw new SyntaxErrorException(
                        _stream.Expression,
                        $"Expected name after \"{(isNullSafe ? "?." : ".")}\", got \"{token.Value}\" ({token.Type})",
                        token.Cursor);
                }

                var arg = new ConstantNode(token.Value!.ToString()!, isIdentifier: true);
                _stream.Next();

                if (_stream.Current.Test(TokenType.Punctuation, "("))
                {
                    var arguments = ParseArguments();
                    node = new GetAttrNode(node, arg, arguments, GetAttrType.MethodCall, isNullSafe);
                }
                else
                {
                    node = new GetAttrNode(node, arg, new ArgumentsNode(), GetAttrType.PropertyCall, isNullSafe);
                }
            }
            else if (token.Test(TokenType.Punctuation, "["))
            {
                _stream.Next();
                var arg = ParseExpression();
                _stream.Expect(TokenType.Punctuation, "]");
                node = new GetAttrNode(node, arg, new ArgumentsNode(), GetAttrType.ArrayCall);
            }
            else
            {
                break;
            }

            token = _stream.Current;
        }

        return node;
    }

    private ArgumentsNode ParseArguments()
    {
        var args = new ArgumentsNode();
        _stream.Expect(TokenType.Punctuation, "(", "A list of arguments must begin with an opening parenthesis");

        while (!_stream.Current.Test(TokenType.Punctuation, ")"))
        {
            if (args.Elements.Count > 0)
                _stream.Expect(TokenType.Punctuation, ",", "Arguments must be separated by a comma");

            args.AddElement(ParseExpression());
        }

        _stream.Expect(TokenType.Punctuation, ")", "A list of arguments must be closed by a closing parenthesis");
        return args;
    }
}
