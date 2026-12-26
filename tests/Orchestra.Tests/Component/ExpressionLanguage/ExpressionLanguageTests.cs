using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.ExpressionLanguage.Exception;
using Xunit;

namespace Orchestra.Tests.Component.ExpressionLanguage;

public class ExpressionLanguageTests
{
    private sealed record UserRecord(string Email, int Age, bool IsActive);

    [Fact]
    public void EvaluateBool_HandlesLogicalOperatorsParenthesesAndPropertyPaths()
    {
        var evaluator = new ExpressionEvaluator();
        var vars = new Dictionary<string, object?>
        {
            ["user"] = new UserRecord("ada@orchestra.dev", 28, true),
            ["minAge"] = 18
        };

        Assert.True(evaluator.EvaluateBool("user.isActive and (user.age >= minAge or user.email == 'admin@orchestra.dev')", vars));
        Assert.False(evaluator.EvaluateBool("not user.isActive || user.age < 18", vars));
        Assert.True(evaluator.EvaluateBool("!(user.age == 10)", vars));
    }

    [Fact]
    public void RegisterFunction_ExecutesCustomFunctionsWithArguments()
    {
        var evaluator = new ExpressionEvaluator();
        evaluator.RegisterFunction("is_granted", args => args[0]?.ToString() == "ROLE_ADMIN");

        Assert.True(evaluator.EvaluateBool("is_granted('ROLE_ADMIN')"));
        Assert.False(evaluator.EvaluateBool("is_granted('ROLE_USER')"));
    }

    [Fact]
    public void Evaluate_ThrowsSyntaxErrorException_OnMalformedExpressionOrUnknownFunction()
    {
        var evaluator = new ExpressionEvaluator();

        var parenEx = Assert.Throws<SyntaxErrorException>(() => evaluator.EvaluateBool("(1 == 1"));
        Assert.IsAssignableFrom<IExpressionLanguageException>(parenEx);

        var fnEx = Assert.Throws<SyntaxErrorException>(() => evaluator.EvaluateBool("unknown_fn(1)"));
        Assert.IsAssignableFrom<IExpressionLanguageException>(fnEx);
    }
}