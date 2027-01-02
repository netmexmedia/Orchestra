using System.Text.Json.Serialization;

namespace Orchestra.Component.ExpressionLanguage.Node;

public sealed class ArgumentsNode : ArrayNode
{
    public ArgumentsNode()
    {
    }

    [JsonConstructor]
    public ArgumentsNode(IReadOnlyList<ArrayElement>? elements)
        : base(elements)
    {
    }

    public override void Compile(Compiler compiler)
        => CompileArguments(compiler, withBrackets: false);
}