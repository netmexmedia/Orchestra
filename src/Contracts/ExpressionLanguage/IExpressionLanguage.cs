namespace Orchestra.Contracts.ExpressionLanguage;

public interface IExpressionLanguage
{
    object? Evaluate(string expression, IDictionary<string, object?>? variables = null);
    bool EvaluateBool(string expression, IDictionary<string, object?>? variables = null);
    void RegisterFunction(string name, Func<object?[], object?> implementation);
}