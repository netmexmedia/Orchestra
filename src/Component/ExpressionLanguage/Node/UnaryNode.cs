using System.Globalization;
using System.Text.Json.Serialization;
using Orchestra.Component.ExpressionLanguage.Exception;

namespace Orchestra.Component.ExpressionLanguage.Node;

public sealed class UnaryNode : Node
{
    public string Operator { get; }
    public Node Operand { get; }

    [JsonConstructor]
    public UnaryNode(string @operator, Node operand)
        : base(
            nodes: new Dictionary<string, Node> { ["node"] = operand },
            attributes: new Dictionary<string, object?> { ["operator"] = @operator })
    {
        Operator = @operator;
        Operand = operand;
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, Contracts.ExpressionLanguage.ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
    {
        var value = Operand.Evaluate(functions, values);

        return Operator switch
        {
            "not" or "!" => !ExpressionRuntime.ToBoolean(value),
            "-" => -ExpressionRuntime.ToDecimal(value, $"Unary '-' requires a numeric operand, got '{value?.GetType().Name ?? "null"}'."),
            "+" => ExpressionRuntime.ToDecimal(value, $"Unary '+' requires a numeric operand, got '{value?.GetType().Name ?? "null"}'."),
            "~" => ~Convert.ToInt64(value ?? 0, CultureInfo.InvariantCulture),
            _ => throw new ExpressionLanguageException($"Unsupported unary operator \"{Operator}\".")
        };
    }

    public override void Compile(Compiler compiler)
    {
        var csharpOp = Operator == "not" ? "!" : Operator;
        compiler
            .Raw("(")
            .Raw(csharpOp)
            .Compile(Operand)
            .Raw(")");
    }
}