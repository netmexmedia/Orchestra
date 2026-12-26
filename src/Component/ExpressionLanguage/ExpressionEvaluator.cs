using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Orchestra.Component.ExpressionLanguage.Exception;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage;

public partial class ExpressionEvaluator : IExpressionLanguage
{
    [GeneratedRegex(@"^([a-zA-Z_][a-zA-Z0-9_]*)\((.*)\)$")]
    private static partial Regex FunctionCallRegex();

    private readonly Dictionary<string, Func<object?[], object?>> _functions = new(StringComparer.OrdinalIgnoreCase);

    public void RegisterFunction(string name, Func<object?[], object?> implementation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(implementation);
        _functions[name] = implementation;
    }

    public bool EvaluateBool(string expression, IDictionary<string, object?>? variables = null)
        => Convert.ToBoolean(Evaluate(expression, variables) ?? false, CultureInfo.InvariantCulture);

    public object? Evaluate(string expression, IDictionary<string, object?>? variables = null)
    {
        ArgumentNullException.ThrowIfNull(expression);

        if (!IsBalancedParens(expression))
            throw new SyntaxErrorException(expression, $"Unbalanced parentheses in expression \"{expression}\".");

        var vars = variables is not null
            ? new Dictionary<string, object?>(variables, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        try
        {
            return EvalOr(expression.Trim(), vars);
        }
        catch (System.Exception ex) when (ex is not IExpressionLanguageException)
        {
            throw new SyntaxErrorException(expression, $"Failed to evaluate expression \"{expression}\": {ex.Message}", ex);
        }
    }

    private object? EvalOr(string expr, IDictionary<string, object?> vars)
    {
        var parts = SplitTopLevel(expr, ExpressionOperators.OrOperators);
        if (parts.Count > 1)
            return parts.Any(p => Convert.ToBoolean(EvalAnd(p, vars) ?? false, CultureInfo.InvariantCulture));

        return EvalAnd(expr, vars);
    }

    private object? EvalAnd(string expr, IDictionary<string, object?> vars)
    {
        var parts = SplitTopLevel(expr, ExpressionOperators.AndOperators);
        if (parts.Count > 1)
            return parts.All(p => Convert.ToBoolean(EvalComparison(p, vars) ?? false, CultureInfo.InvariantCulture));

        return EvalComparison(expr, vars);
    }

    private object? EvalComparison(string expr, IDictionary<string, object?> vars)
    {
        expr = expr.Trim();
        if (expr.StartsWith('(') && expr.EndsWith(')') && IsBalancedParens(expr[1..^1]))
            return EvalOr(expr[1..^1], vars);

        if (expr.StartsWith(ExpressionOperators.NotWordPrefix, StringComparison.OrdinalIgnoreCase))
            return !Convert.ToBoolean(EvalComparison(expr[ExpressionOperators.NotWordPrefix.Length..], vars) ?? false, CultureInfo.InvariantCulture);

        if (expr.StartsWith(ExpressionOperators.NotSymbolPrefix))
            return !Convert.ToBoolean(EvalComparison(expr[1..], vars) ?? false, CultureInfo.InvariantCulture);

        foreach (var op in ExpressionOperators.ComparisonOperators)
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
        if (token.Equals(ExpressionOperators.TrueLiteral, StringComparison.OrdinalIgnoreCase)) return true;
        if (token.Equals(ExpressionOperators.FalseLiteral, StringComparison.OrdinalIgnoreCase)) return false;
        if (token.Equals(ExpressionOperators.NullLiteral, StringComparison.OrdinalIgnoreCase)) return null;

        if ((token.StartsWith('\'') && token.EndsWith('\'')) || (token.StartsWith('"') && token.EndsWith('"')))
            return token[1..^1];

        if (decimal.TryParse(token, NumberStyles.Number, CultureInfo.InvariantCulture, out var num))
            return num;

        var fnMatch = FunctionCallRegex().Match(token);
        if (fnMatch.Success)
        {
            var fnName = fnMatch.Groups[1].Value;
            if (!_functions.TryGetValue(fnName, out var fn))
                throw new SyntaxErrorException(token, $"Unknown function \"{fnName}\" in expression.");

            var rawArgs = fnMatch.Groups[2].Value;
            var args = string.IsNullOrWhiteSpace(rawArgs)
                ? []
                : SplitTopLevel(rawArgs, [ExpressionOperators.ArgumentSeparator]).Select(a => ResolveValue(a, vars)).ToArray();
            return fn(args);
        }

        var segments = token.Split('.');
        if (!vars.TryGetValue(segments[0], out var current))
            return null;

        for (var i = 1; i < segments.Length && current is not null; i++)
        {
            var segment = segments[i];
            if (current is IDictionary dict)
            {
                current = dict.Contains(segment) ? dict[segment] : null;
                continue;
            }

            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
            var type = current.GetType();
            var prop = type.GetProperty(segment, flags);
            if (prop is not null)
                current = prop.GetValue(current);
            else
                current = type.GetField(segment, flags)?.GetValue(current);
        }

        return current;
    }

    private static bool Compare(object? left, object? right, string op)
    {
        if (TryToDecimal(left, out var leftDec) && TryToDecimal(right, out var rightDec))
        {
            var cmpNum = decimal.Compare(leftDec, rightDec);
            return op switch
            {
                "==" => cmpNum == 0,
                "!=" => cmpNum != 0,
                ">" => cmpNum > 0,
                "<" => cmpNum < 0,
                ">=" => cmpNum >= 0,
                "<=" => cmpNum <= 0,
                _ => false
            };
        }

        if (op == "==") return Equals(left?.ToString(), right?.ToString());
        if (op == "!=") return !Equals(left?.ToString(), right?.ToString());

        if (left is IComparable cmp && right is not null)
        {
            var convertedRight = Convert.ChangeType(right, left.GetType(), CultureInfo.InvariantCulture);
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

    private static bool TryToDecimal(object? value, out decimal result)
    {
        if (value is decimal d)
        {
            result = d;
            return true;
        }

        if (value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double)
        {
            result = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            return true;
        }

        result = 0m;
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
        var inQuote = false;
        var quoteChar = '\0';

        foreach (var c in s)
        {
            if (inQuote)
            {
                if (c == quoteChar) inQuote = false;
                continue;
            }
            if (c is '\'' or '"') { inQuote = true; quoteChar = c; continue; }
            if (c == '(') depth++;
            else if (c == ')') { depth--; if (depth < 0) return false; }
        }
        return depth == 0;
    }
}
