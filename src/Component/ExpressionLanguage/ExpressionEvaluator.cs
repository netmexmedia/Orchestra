using System.Reflection;
using System.Text.RegularExpressions;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage;

public class ExpressionEvaluator : IExpressionLanguage
{
    private readonly Dictionary<string, Func<object?[], object?>> _functions = new(StringComparer.OrdinalIgnoreCase);

    public void RegisterFunction(string name, Func<object?[], object?> implementation)
        => _functions[name] = implementation;

    public bool EvaluateBool(string expression, IDictionary<string, object?>? variables = null)
        => Convert.ToBoolean(Evaluate(expression, variables) ?? false);

    public object? Evaluate(string expression, IDictionary<string, object?>? variables = null)
    {
        var vars = variables is not null
            ? new Dictionary<string, object?>(variables, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        return EvalOr(expression.Trim(), vars);
    }

    private object? EvalOr(string expr, IDictionary<string, object?> vars)
    {
        var parts = SplitTopLevel(expr, [" or ", " || "]);
        if (parts.Count > 1)
            return parts.Any(p => Convert.ToBoolean(EvalAnd(p, vars) ?? false));

        return EvalAnd(expr, vars);
    }

    private object? EvalAnd(string expr, IDictionary<string, object?> vars)
    {
        var parts = SplitTopLevel(expr, [" and ", " && "]);
        if (parts.Count > 1)
            return parts.All(p => Convert.ToBoolean(EvalComparison(p, vars) ?? false));

        return EvalComparison(expr, vars);
    }

    private object? EvalComparison(string expr, IDictionary<string, object?> vars)
    {
        expr = expr.Trim();
        if (expr.StartsWith('(') && expr.EndsWith(')') && IsBalancedParens(expr[1..^1]))
            return EvalOr(expr[1..^1], vars);

        if (expr.StartsWith("not ", StringComparison.OrdinalIgnoreCase))
            return !Convert.ToBoolean(EvalComparison(expr[4..], vars) ?? false);

        if (expr.StartsWith('!'))
            return !Convert.ToBoolean(EvalComparison(expr[1..], vars) ?? false);

        foreach (var op in new[] { "==", "!=", ">=", "<=", ">", "<" })
        {
            var idx = FindTopLevelOperator(expr, op);
            if (idx > 0)
            {
                var left = ResolveValue(expr[..idx].Trim(), vars);
                var right = ResolveValue(expr[(idx + op.Length)..].Trim(), vars);
                return Compare(left, right, op);
            }
        }

        return ResolveValue(expr, vars);
    }

    private object? ResolveValue(string token, IDictionary<string, object?> vars)
    {
        token = token.Trim();
        if (token.Equals("true", StringComparison.OrdinalIgnoreCase)) return true;
        if (token.Equals("false", StringComparison.OrdinalIgnoreCase)) return false;
        if (token.Equals("null", StringComparison.OrdinalIgnoreCase)) return null;

        if ((token.StartsWith('\'') && token.EndsWith('\'')) || (token.StartsWith('"') && token.EndsWith('"')))
            return token[1..^1];

        if (decimal.TryParse(token, out var num))
            return num;

        // Function call: e.g. is_granted('ROLE_ADMIN')
        var fnMatch = Regex.Match(token, @"^([a-zA-Z_][a-zA-Z0-9_]*)\((.*)\)$");
        if (fnMatch.Success && _functions.TryGetValue(fnMatch.Groups[1].Value, out var fn))
        {
            var rawArgs = fnMatch.Groups[2].Value;
            var args = string.IsNullOrWhiteSpace(rawArgs)
                ? []
                : SplitTopLevel(rawArgs, [","]).Select(a => ResolveValue(a, vars)).ToArray();
            return fn(args);
        }

        // Dot property path: e.g. user.UserIdentifier or object.AuthorEmail
        var segments = token.Split('.');
        if (!vars.TryGetValue(segments[0], out var current))
            return null;

        for (var i = 1; i < segments.Length && current is not null; i++)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
            var type = current.GetType();
            var prop = type.GetProperty(segments[i], flags);
            if (prop is not null)
                current = prop.GetValue(current);
            else
                current = type.GetField(segments[i], flags)?.GetValue(current);
        }

        return current;
    }

    private static bool Compare(object? left, object? right, string op)
    {
        if (op == "==") return Equals(left?.ToString(), right?.ToString());
        if (op == "!=") return !Equals(left?.ToString(), right?.ToString());

        if (left is IComparable cmp && right is not null)
        {
            var convertedRight = Convert.ChangeType(right, left.GetType());
            var result = cmp.CompareTo(convertedRight);
            return op switch
            {
                ">" => result > 0,
                "<" => result < 0,
                ">=" => result >= 0,
                "<=" => result <= 0,
                _ => false
            };
        }
        return false;
    }

    private static List<string> SplitTopLevel(string input, string[] separators)
    {
        var results = new List<string>();
        var depth = 0;
        var inQuote = false;
        var quoteChar = '\0';
        var lastSplit = 0;

        for (var i = 0; i < input.Length; i++)
        {
            var c = input[i];
            if (inQuote)
            {
                if (c == quoteChar) inQuote = false;
                continue;
            }
            if (c is '\'' or '"') { inQuote = true; quoteChar = c; continue; }
            if (c == '(') { depth++; continue; }
            if (c == ')') { depth--; continue; }

            if (depth == 0)
            {
                foreach (var sep in separators)
                {
                    if (i + sep.Length <= input.Length &&
                        input.AsSpan(i, sep.Length).Equals(sep.AsSpan(), StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(input[lastSplit..i]);
                        lastSplit = i + sep.Length;
                        i += sep.Length - 1;
                        break;
                    }
                }
            }
        }

        results.Add(input[lastSplit..]);
        return results;
    }

    private static int FindTopLevelOperator(string input, string op)
    {
        var depth = 0;
        var inQuote = false;
        var quoteChar = '\0';

        for (var i = 0; i <= input.Length - op.Length; i++)
        {
            var c = input[i];
            if (inQuote) { if (c == quoteChar) inQuote = false; continue; }
            if (c is '\'' or '"') { inQuote = true; quoteChar = c; continue; }
            if (c == '(') { depth++; continue; }
            if (c == ')') { depth--; continue; }

            if (depth == 0 && input.AsSpan(i, op.Length).SequenceEqual(op.AsSpan()))
                return i;
        }
        return -1;
    }

    private static bool IsBalancedParens(string s)
    {
        var depth = 0;
        foreach (var c in s)
        {
            if (c == '(') depth++;
            else if (c == ')') { depth--; if (depth < 0) return false; }
        }
        return depth == 0;
    }
}