namespace Orchestra.Contracts.ExpressionLanguage;

public interface IExpressionFunctionProvider
{
    IEnumerable<ExpressionFunction> GetFunctions();
}