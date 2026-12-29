namespace Orchestra.Contracts.ExpressionLanguage;

public sealed class ExpressionFunction
{
    public string Name { get; }
    public Func<IReadOnlyDictionary<string, object?>, object?[], string> Compiler { get; }
    public Func<IReadOnlyDictionary<string, object?>, object?[], object?> Evaluator { get; }

    public ExpressionFunction(
        string name,
        Func<IReadOnlyDictionary<string, object?>, object?[], string> compiler,
        Func<IReadOnlyDictionary<string, object?>, object?[], object?> evaluator)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(compiler);
        ArgumentNullException.ThrowIfNull(evaluator);

        Name = name;
        Compiler = compiler;
        Evaluator = evaluator;
    }

    public ExpressionFunction(string name, Func<object?[], object?> evaluator)
        : this(
            name,
            (_, args) => $"{name}({string.Join(", ", args)})",
            (_, args) => evaluator(args))
    {
    }
}