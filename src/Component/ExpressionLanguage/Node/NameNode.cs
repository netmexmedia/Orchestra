using System.Text.Json.Serialization;

namespace Orchestra.Component.ExpressionLanguage.Node;

public sealed class NameNode : Node
{
    public string Name { get; }

    [JsonConstructor]
    public NameNode(string name)
        : base(attributes: new Dictionary<string, object?> { ["name"] = name })
    {
        Name = name;
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, Contracts.ExpressionLanguage.ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
    {
        if (values.TryGetValue(Name, out var value))
            return value;

        return null;
    }

    public override void Compile(Compiler compiler)
        => compiler.Raw(Name);
}