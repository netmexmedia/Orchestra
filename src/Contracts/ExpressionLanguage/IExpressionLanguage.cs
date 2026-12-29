namespace Orchestra.Contracts.ExpressionLanguage;

public interface IExpressionLanguage
{
    object? Evaluate(string expression, IDictionary<string, object?>? variables = null);
    bool EvaluateBool(string expression, IDictionary<string, object?>? variables = null);
    string Compile(string expression, IEnumerable<string>? names = null);
    void Lint(string expression, IEnumerable<string>? names = null);
    void Register(string name, Func<IReadOnlyDictionary<string, object?>, object?[], string> compiler, Func<IReadOnlyDictionary<string, object?>, object?[], object?> evaluator);
    void RegisterFunction(string name, Func<object?[], object?> implementation);
    void RegisterProvider(IExpressionFunctionProvider provider);
}