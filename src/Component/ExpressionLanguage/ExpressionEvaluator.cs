using Orchestra.Contracts.Cache;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage;

public class ExpressionEvaluator : ExpressionLanguage
{
    public ExpressionEvaluator(
        ICacheItemPool? cache = null,
        IEnumerable<IExpressionFunctionProvider>? providers = null)
        : base(cache, providers)
    {
    }
}