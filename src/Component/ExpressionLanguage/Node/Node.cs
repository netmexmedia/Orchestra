using System.Text.Json.Serialization;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage.Node;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$node")]
[JsonDerivedType(typeof(ConstantNode), "const")]
[JsonDerivedType(typeof(NameNode), "name")]
[JsonDerivedType(typeof(UnaryNode), "unary")]
[JsonDerivedType(typeof(BinaryNode), "binary")]
[JsonDerivedType(typeof(ArrayNode), "array")]
[JsonDerivedType(typeof(ArgumentsNode), "args")]
[JsonDerivedType(typeof(FunctionNode), "func")]
[JsonDerivedType(typeof(GetAttrNode), "getattr")]
[JsonDerivedType(typeof(ConditionalNode), "cond")]
[JsonDerivedType(typeof(NullCoalesceNode), "coalesce")]
public abstract class Node
{
    [JsonIgnore]
    public IReadOnlyDictionary<string, Node> Nodes { get; }

    [JsonIgnore]
    public IReadOnlyDictionary<string, object?> Attributes { get; }

    protected Node(
        IReadOnlyDictionary<string, Node>? nodes = null,
        IReadOnlyDictionary<string, object?>? attributes = null)
    {
        Nodes = nodes ?? new Dictionary<string, Node>();
        Attributes = attributes ?? new Dictionary<string, object?>();
    }

    public abstract object? Evaluate(
        IReadOnlyDictionary<string, ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values);

    public abstract void Compile(Compiler compiler);
}