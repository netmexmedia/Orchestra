using System.Text.Json.Serialization;

namespace Orchestra.Component.ExpressionLanguage;

public class ParsedExpression : Expression
{
    [JsonPropertyName("nodes")]
    public Node.Node Nodes { get; }

    [JsonConstructor]
    public ParsedExpression(string rawExpression, Node.Node nodes)
        : base(rawExpression)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        Nodes = nodes;
    }
}