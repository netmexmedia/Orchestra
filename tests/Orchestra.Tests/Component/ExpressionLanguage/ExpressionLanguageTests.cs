using Orchestra.Component.Cache.Adapter;
using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.ExpressionLanguage.Exception;
using Orchestra.Contracts.ExpressionLanguage;
using Xunit;

namespace Orchestra.Tests.Component.ExpressionLanguage;

public sealed class ExpressionLanguageTests
{
    private sealed record UserRecord(string Email, int Age, bool IsActive, IReadOnlyList<string> Roles)
    {
        public bool HasRole(string role) => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
        public string FormatTag(string prefix = "user") => $"{prefix}:{Email}";
    }

    private sealed class CustomFunctionProvider : IExpressionFunctionProvider
    {
        public IEnumerable<ExpressionFunction> GetFunctions()
        {
            yield return new ExpressionFunction(
                "is_granted",
                (_, args) => $"Auth.IsGranted({args[0]})",
                (_, args) => string.Equals(args[0]?.ToString(), "ROLE_ADMIN", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void EvaluateBool_HandlesLogicalOperatorsParenthesesAndPropertyPaths()
    {
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage();
        var vars = new Dictionary<string, object?>
        {
            ["user"] = new UserRecord("ada@orchestra.dev", 28, true, ["ROLE_USER"]),
            ["minAge"] = 18
        };

        Assert.True(engine.EvaluateBool("user.isActive and (user.age >= minAge or user.email == 'admin@orchestra.dev')", vars));
        Assert.False(engine.EvaluateBool("not user.isActive || user.age < 18", vars));
        Assert.True(engine.EvaluateBool("!(user.age == 10)", vars));
        Assert.True(engine.EvaluateBool("not(user.age == 10)", vars));
    }

    [Fact]
    public void Evaluate_HandlesArithmeticPrecedencePowerUnaryAndStringConcatenation()
    {
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage();

        Assert.Equal(14m, engine.Evaluate("2 + 3 * 4"));
        Assert.Equal(20m, engine.Evaluate("(2 + 3) * 4"));
        Assert.Equal(512m, engine.Evaluate("2 ** 3 ** 2")); // right-associative: 2^(3^2) = 512
        Assert.Equal(-7m, engine.Evaluate("-3 + -4"));
        Assert.Equal(1m, engine.Evaluate("10 % 3"));
        Assert.Equal("Hello, Ada!", engine.Evaluate("'Hello, ' ~ name ~ '!'", new Dictionary<string, object?> { ["name"] = "Ada" }));
    }

    [Fact]
    public void Evaluate_HandlesEscapedStringsHexAndScientificNumbers()
    {
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage();

        Assert.Equal("it's \"ok\"", engine.Evaluate(@"'it\'s ""ok""'"));
        Assert.Equal(255m, engine.Evaluate("0xFF"));
        Assert.Equal(2500m, engine.Evaluate("2.5e3"));
    }

    [Fact]
    public void Evaluate_HandlesMembershipRegexStringOperatorsAndRange()
    {
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage();
        var vars = new Dictionary<string, object?>
        {
            ["role"] = "ROLE_EDITOR",
            ["roles"] = new[] { "ROLE_USER", "ROLE_EDITOR" },
            ["email"] = "Ada@Orchestra.dev"
        };

        Assert.True(engine.EvaluateBool("role in roles", vars));
        Assert.False(engine.EvaluateBool("'ROLE_ADMIN' in roles", vars));
        Assert.True(engine.EvaluateBool("'ROLE_ADMIN' not in roles", vars));
        Assert.True(engine.EvaluateBool("3 in 1..5"));
        Assert.True(engine.EvaluateBool("email matches '/^ada@orchestra\\.dev$/i'", vars));
        Assert.True(engine.EvaluateBool("email starts with 'Ada@'", vars));
        Assert.True(engine.EvaluateBool("email ends with '.dev'", vars));
        Assert.True(engine.EvaluateBool("email contains 'Orchestra'", vars));
    }

    [Fact]
    public void Evaluate_HandlesMethodCallsIndexingNullSafeAndTernaryOperators()
    {
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage();
        var vars = new Dictionary<string, object?>
        {
            ["user"] = new UserRecord("ada@orchestra.dev", 28, true, ["ROLE_USER", "ROLE_EDITOR"]),
            ["guest"] = null,
            ["map"] = new Dictionary<string, object?> { ["env"] = "prod" }
        };

        Assert.True(engine.EvaluateBool("user.HasRole('role_editor')", vars));
        Assert.Equal("user:ada@orchestra.dev", engine.Evaluate("user.FormatTag()", vars));
        Assert.Equal("staff:ada@orchestra.dev", engine.Evaluate("user.FormatTag('staff')", vars));
        Assert.Equal("ROLE_EDITOR", engine.Evaluate("user.Roles[1]", vars));
        Assert.Equal("prod", engine.Evaluate("map['env']", vars));
        Assert.Null(engine.Evaluate("guest?.Email", vars));
        Assert.Null(engine.Evaluate("guest?.HasRole('ADMIN')", vars));
        Assert.Equal("anonymous", engine.Evaluate("guest?.Email ?? 'anonymous'", vars));
        Assert.Equal("adult", engine.Evaluate("user.Age >= 18 ? 'adult' : 'minor'", vars));
        Assert.Equal("fallback", engine.Evaluate("'' ?: 'fallback'"));
    }

    [Fact]
    public void Evaluate_HandlesBuiltInFunctionsAndProviders()
    {
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage(providers: [new CustomFunctionProvider()]);

        Assert.Equal(2m, engine.Evaluate("min(10, 2, 8)"));
        Assert.Equal(10m, engine.Evaluate("max([10, 2, 8])"));
        Assert.Equal(3.14m, engine.Evaluate("round(3.14159, 2)"));
        Assert.Equal("ORCHESTRA", engine.Evaluate("upper(trim('  orchestra  '))"));
        Assert.Equal("a-b-c", engine.Evaluate("join(split('a,b,c', ','), '-')"));
        Assert.Equal(3m, engine.Evaluate("count([1, 2, 3])"));
        Assert.True(engine.EvaluateBool("empty('')"));
        Assert.True(engine.EvaluateBool("is_granted('ROLE_ADMIN')"));
        Assert.False(engine.EvaluateBool("is_granted('ROLE_USER')"));
    }

    [Fact]
    public void CompileAndLint_GenerateCSharpAndValidateAllowedVariableNames()
    {
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage(providers: [new CustomFunctionProvider()]);

        var compiled = engine.Compile("user.Age >= 18 && is_granted('ROLE_ADMIN')", ["user"]);
        Assert.Equal("((user.Age >= 18) && Auth.IsGranted(\"ROLE_ADMIN\"))", compiled);

        engine.Lint("user.Age >= 18", ["user"]);

        var unknownVarEx = Assert.Throws<SyntaxErrorException>(() => engine.Lint("other.Age >= 18", ["user"]));
        Assert.Contains("other", unknownVarEx.Message);
    }

    [Fact]
    public void Parse_CachesAstInMemoryAndICacheItemPool()
    {
        var pool = new ArrayAdapter();
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage(cache: pool);

        var first = engine.Parse("a + b * 2", ["a", "b"]);
        var second = engine.Parse("a + b * 2", ["b", "a"]);
        Assert.Same(first, second);

        // Fresh engine sharing the same ICacheItemPool hits the pool cache
        var secondEngine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage(cache: pool);
        var fromPool = secondEngine.Parse("a + b * 2", ["a", "b"]);
        Assert.Equal(13m, secondEngine.Evaluate(fromPool, new Dictionary<string, object?> { ["a"] = 3, ["b"] = 5 }));
    }

    [Fact]
    public void Evaluate_ThrowsSyntaxErrorException_OnMalformedExpressions()
    {
        var engine = new Orchestra.Component.ExpressionLanguage.ExpressionLanguage();

        var parenEx = Assert.Throws<SyntaxErrorException>(() => engine.EvaluateBool("(1 == 1"));
        Assert.IsAssignableFrom<IExpressionLanguageException>(parenEx);

        var fnEx = Assert.Throws<SyntaxErrorException>(() => engine.EvaluateBool("unknown_fn(1)"));
        Assert.IsAssignableFrom<IExpressionLanguageException>(fnEx);

        Assert.Throws<SyntaxErrorException>(() => engine.Evaluate("'unterminated"));
        Assert.Throws<SyntaxErrorException>(() => engine.Evaluate("1 + * 2"));
    }

    [Fact]
    public void ExpressionEvaluator_RemainsCompatibleWithExistingCallers()
    {
        var evaluator = new ExpressionEvaluator();
        evaluator.RegisterFunction("is_granted", args => args[0]?.ToString() == "ROLE_USER");

        var vars = new Dictionary<string, object?>
        {
            ["user"] = new { Email = "author@orchestra.dev" },
            ["post"] = new { AuthorEmail = "author@orchestra.dev" }
        };

        Assert.True(evaluator.EvaluateBool("post.AuthorEmail == user.Email and not is_granted('ROLE_ADMIN')", vars));
    }
}
