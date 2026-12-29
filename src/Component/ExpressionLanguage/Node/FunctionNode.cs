using System.Text.Json.Serialization;
using Orchestra.Component.ExpressionLanguage.Exception;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage.Node;

public sealed class FunctionNode : Node
{
    public string Name { get; }
    public ArgumentsNode Arguments { get; }

    [JsonConstructor]
    public FunctionNode(string name, ArgumentsNode arguments)
        : base(
            nodes: new Dictionary<string, Node> { ["arguments"] = arguments },
            attributes: new Dictionary<string, object?> { ["name"] = name })
    {
        Name = name;
        Arguments = arguments;
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
    {
        if (!functions.TryGetValue(Name, out var function))
            throw new SyntaxErrorException(Name, $"Unknown function \"{Name}\" in expression.");

        var evaluatedArgs = new object?[Arguments.Elements.Count];
        for (var i = 0; i < Arguments.Elements.Count; i++)
            evaluatedArgs[i] = Arguments.Elements[i].Value.Evaluate(functions, values);

        return function.Evaluator(values, evaluatedArgs);
    }

    public override void Compile(Compiler compiler)
    {
        if (compiler.Functions.TryGetValue(Name, out var function))
        {
            var argCompilers = new object?[Arguments.Elements.Count];
            for (var i = 0; i < Arguments.Elements.Count; i++)
            {
                var sub = new Compiler(compiler.Functions);
                sub.Compile(Arguments.Elements[i].Value);
                argCompilers[i] = sub.GetSource();
            }

            compiler.Raw(function.Compiler(new Dictionary<string, object?>(), argCompilers));
            return;
        }

        compiler
            .Raw(Name)
            .Raw("(")
            .Compile(Arguments)
            .Raw(")");
    }
}