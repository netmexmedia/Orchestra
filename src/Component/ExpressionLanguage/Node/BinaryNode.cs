using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Orchestra.Component.ExpressionLanguage.Exception;

namespace Orchestra.Component.ExpressionLanguage.Node;

public sealed class BinaryNode : Node
{
    public string Operator { get; }
    public Node Left { get; }
    public Node Right { get; }

    public BinaryNode(string @operator, Node left, Node right)
        : base(
            nodes: new Dictionary<string, Node> { ["left"] = left, ["right"] = right },
            attributes: new Dictionary<string, object?> { ["operator"] = @operator })
    {
        Operator = @operator;
        Left = left;
        Right = right;
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, Contracts.ExpressionLanguage.ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
    {
        // Short-circuiting logical operators
        if (Operator is "or" or "||")
            return ExpressionRuntime.ToBoolean(Left.Evaluate(functions, values))
                   || ExpressionRuntime.ToBoolean(Right.Evaluate(functions, values));

        if (Operator is "and" or "&&")
            return ExpressionRuntime.ToBoolean(Left.Evaluate(functions, values))
                   && ExpressionRuntime.ToBoolean(Right.Evaluate(functions, values));

        var left = Left.Evaluate(functions, values);
        var right = Right.Evaluate(functions, values);

        return Operator switch
        {
            "xor" => ExpressionRuntime.ToBoolean(left) ^ ExpressionRuntime.ToBoolean(right),

            "|" => Convert.ToInt64(left ?? 0, CultureInfo.InvariantCulture) | Convert.ToInt64(right ?? 0, CultureInfo.InvariantCulture),
            "^" => Convert.ToInt64(left ?? 0, CultureInfo.InvariantCulture) ^ Convert.ToInt64(right ?? 0, CultureInfo.InvariantCulture),
            "&" => Convert.ToInt64(left ?? 0, CultureInfo.InvariantCulture) & Convert.ToInt64(right ?? 0, CultureInfo.InvariantCulture),

            "==" => ExpressionRuntime.AreEqual(left, right),
            "!=" => !ExpressionRuntime.AreEqual(left, right),
            "===" => ExpressionRuntime.AreStrictlyEqual(left, right),
            "!==" => !ExpressionRuntime.AreStrictlyEqual(left, right),

            "<" => ExpressionRuntime.Compare(left, right) < 0,
            ">" => ExpressionRuntime.Compare(left, right) > 0,
            "<=" => ExpressionRuntime.Compare(left, right) <= 0,
            ">=" => ExpressionRuntime.Compare(left, right) >= 0,

            "in" => ExpressionRuntime.ContainsItem(right, left),
            "not in" => !ExpressionRuntime.ContainsItem(right, left),

            "matches" => EvaluateMatches(left, right),
            "starts with" => EvaluateStartsWith(left, right),
            "ends with" => EvaluateEndsWith(left, right),
            "contains" => EvaluateContainsString(left, right),

            ".." => CreateRange(left, right),

            "+" => ExpressionRuntime.ToDecimal(left) + ExpressionRuntime.ToDecimal(right),
            "-" => ExpressionRuntime.ToDecimal(left) - ExpressionRuntime.ToDecimal(right),
            "*" => ExpressionRuntime.ToDecimal(left) * ExpressionRuntime.ToDecimal(right),
            "/" => Divide(left, right),
            "%" => Modulo(left, right),
            "**" => (decimal)Math.Pow((double)ExpressionRuntime.ToDecimal(left), (double)ExpressionRuntime.ToDecimal(right)),
            "~" => string.Concat(Convert.ToString(left, CultureInfo.InvariantCulture), Convert.ToString(right, CultureInfo.InvariantCulture)),

            _ => throw new ExpressionLanguageException($"Unsupported binary operator \"{Operator}\".")
        };
    }

    private static decimal Divide(object? left, object? right)
    {
        var divisor = ExpressionRuntime.ToDecimal(right);
        if (divisor == 0m)
            throw new ExpressionLanguageException("Division by zero.");
        return ExpressionRuntime.ToDecimal(left) / divisor;
    }

    private static decimal Modulo(object? left, object? right)
    {
        var divisor = ExpressionRuntime.ToDecimal(right);
        if (divisor == 0m)
            throw new ExpressionLanguageException("Modulo by zero.");
        return ExpressionRuntime.ToDecimal(left) % divisor;
    }

    private static bool EvaluateMatches(object? left, object? right)
    {
        if (left is not string subject || right is not string pattern)
            return false;

        try
        {
            var (normalizedPattern, options) = ParseRegexDelimiterPattern(pattern);
            return Regex.IsMatch(subject, normalizedPattern, options | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        }
        catch (ArgumentException ex)
        {
            throw new SyntaxErrorException(pattern, $"Invalid regular expression \"{pattern}\": {ex.Message}", ex);
        }
    }

    private static (string Pattern, RegexOptions Options) ParseRegexDelimiterPattern(string raw)
    {
        // Supports Symfony/PCRE delimited patterns like `/^foo$/i` as well as standard .NET patterns `^foo$`
        if (raw.Length >= 2 && raw[0] == '/')
        {
            var lastSlash = raw.LastIndexOf('/');
            if (lastSlash > 0)
            {
                var body = raw[1..lastSlash];
                var flags = raw[(lastSlash + 1)..];
                var options = RegexOptions.None;
                foreach (var flag in flags)
                {
                    options |= flag switch
                    {
                        'i' => RegexOptions.IgnoreCase,
                        'm' => RegexOptions.Multiline,
                        's' => RegexOptions.Singleline,
                        'x' => RegexOptions.IgnorePatternWhitespace,
                        _ => RegexOptions.None
                    };
                }
                return (body, options);
            }
        }

        return (raw, RegexOptions.None);
    }

    private static bool EvaluateStartsWith(object? left, object? right)
        => left is string s && right is string prefix && s.StartsWith(prefix, StringComparison.Ordinal);

    private static bool EvaluateEndsWith(object? left, object? right)
        => left is string s && right is string suffix && s.EndsWith(suffix, StringComparison.Ordinal);

    private static bool EvaluateContainsString(object? left, object? right)
        => left is string s && right is string sub && s.Contains(sub, StringComparison.Ordinal);

    private static List<object?> CreateRange(object? left, object? right)
    {
        var start = Convert.ToInt32(ExpressionRuntime.ToDecimal(left));
        var end = Convert.ToInt32(ExpressionRuntime.ToDecimal(right));
        var result = new List<object?>();

        if (start <= end)
        {
            for (var i = start; i <= end; i++)
                result.Add((decimal)i);
        }
        else
        {
            for (var i = start; i >= end; i--)
                result.Add((decimal)i);
        }

        return result;
    }

    public override void Compile(Compiler compiler)
    {
        if (Operator == "**")
        {
            compiler
                .Raw("Math.Pow((double)")
                .Compile(Left)
                .Raw(", (double)")
                .Compile(Right)
                .Raw(")");
            return;
        }

        if (Operator == "~")
        {
            compiler
                .Raw("string.Concat(")
                .Compile(Left)
                .Raw(", ")
                .Compile(Right)
                .Raw(")");
            return;
        }

        if (Operator == "in")
        {
            compiler
                .Compile(Right)
                .Raw(".Contains(")
                .Compile(Left)
                .Raw(")");
            return;
        }

        if (Operator == "not in")
        {
            compiler
                .Raw("!")
                .Compile(Right)
                .Raw(".Contains(")
                .Compile(Left)
                .Raw(")");
            return;
        }

        var csharpOp = Operator switch
        {
            "and" => "&&",
            "or" => "||",
            "xor" => "^",
            "===" => "==",
            "!==" => "!=",
            _ => Operator
        };

        compiler
            .Raw("(")
            .Compile(Left)
            .Raw($" {csharpOp} ")
            .Compile(Right)
            .Raw(")");
    }
}
