using Orchestra.Component.ExpressionLanguage;

namespace Orchestra.Tests.Component.ExpressionLanguage;

public sealed class ExpressionEvaluatorTests
{
    [Fact]
    public void ExpressionEvaluator_EvaluatesOwnerAndRoleRules()
    {
        var eval = new ExpressionEvaluator();
        eval.RegisterFunction("is_granted", args => args[0]?.ToString() == "ROLE_USER");

        var vars = new Dictionary<string, object?>
        {
            ["user"] = new { Email = "author@orchestra.dev" },
            ["post"] = new { AuthorEmail = "author@orchestra.dev" }
        };

        Assert.True(eval.EvaluateBool("post.AuthorEmail == user.Email and not is_granted('ROLE_ADMIN')", vars));
    }
}