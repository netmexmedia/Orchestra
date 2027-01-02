using System.Text.Json.Serialization;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage.Node;

public sealed class ConditionalNode : Node
{
    public Node Condition { get; }
    public Node Expr1 { get; }
    public Node Expr2 { get; }

    [JsonConstructor]
    public ConditionalNode(Node condition, Node expr1, Node expr2)
        : base(nodes: new Dictionary<string, Node>
        {
            ["expr1"] = condition,
            ["expr2"] = expr1,
            ["expr3"] = expr2
        })
    {
        Condition = condition;
        Expr1 = expr1;
        Expr2 = expr2;
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
    {
        var condValue = Condition.Evaluate(functions, values);
        return ExpressionRuntime.ToBoolean(condValue)
            ? Expr1.Evaluate(functions, values)
            : Expr2.Evaluate(functions, values);
    }

    public override void Compile(Compiler compiler)
    {
        compiler
            .Raw("((")
            .Compile(Condition)
            .Raw(") ? (")
            .Compile(Expr1)
            .Raw(") : (")
            .Compile(Expr2)
            .Raw("))");
    }
}