using System.Text.Json.Serialization;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage.Node;

public sealed class NullCoalesceNode : Node
{
    public Node Left { get; }
    public Node Right { get; }

    [JsonConstructor]
    public NullCoalesceNode(Node left, Node right)
        : base(nodes: new Dictionary<string, Node>
        {
            ["expr1"] = left,
            ["expr2"] = right
        })
    {
        Left = left;
        Right = right;
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
        => Left.Evaluate(functions, values) ?? Right.Evaluate(functions, values);

    public override void Compile(Compiler compiler)
    {
        compiler
            .Raw("((")
            .Compile(Left)
            .Raw(") ?? (")
            .Compile(Right)
            .Raw("))");
    }
}