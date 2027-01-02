namespace Orchestra.Component.ExpressionLanguage;

public sealed class SerializedParsedExpression : Expression
{
    private readonly string _nodes;

    public SerializedParsedExpression(string expression, string nodes)
        : base(expression)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        _nodes = nodes;
    }

    public Node.Node GetNodes(Lexer lexer, Parser parser)
    {
        ArgumentNullException.ThrowIfNull(lexer);
        ArgumentNullException.ThrowIfNull(parser);

        var stream = lexer.Tokenize(_nodes);
        return parser.Parse(stream);
    }
}