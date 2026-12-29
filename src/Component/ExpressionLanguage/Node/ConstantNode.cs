using System.Text.Json;
using System.Text.Json.Serialization;

namespace Orchestra.Component.ExpressionLanguage.Node;

public sealed class ConstantNode : Node
{
    public object? Value { get; }
    public bool IsIdentifier { get; }

    [JsonConstructor]
    public ConstantNode(object? value, bool isIdentifier = false)
        : base(attributes: new Dictionary<string, object?> { ["value"] = NormalizeJsonValue(value) })
    {
        Value = NormalizeJsonValue(value);
        IsIdentifier = isIdentifier;
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, Contracts.ExpressionLanguage.ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
        => Value;

    public override void Compile(Compiler compiler)
        => compiler.Repr(Value);

    private static object? NormalizeJsonValue(object? value)
    {
        if (value is not JsonElement element)
            return value;

        return element.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number => element.GetDecimal(),
            JsonValueKind.String => element.GetString(),
            _ => element.ToString()
        };
    }
}