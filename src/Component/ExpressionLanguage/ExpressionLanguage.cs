using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using Orchestra.Component.ExpressionLanguage.Exception;
using Orchestra.Contracts.Cache;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage;

public class ExpressionLanguage : IExpressionLanguage
{
    private readonly ICacheItemPool? _cache;
    private readonly ConcurrentDictionary<string, ParsedExpression> _memoryCache = new(StringComparer.Ordinal);
    private readonly Lock _functionsLock = new();
    private Dictionary<string, ExpressionFunction> _functions = new(StringComparer.OrdinalIgnoreCase);

    public ExpressionLanguage(
        ICacheItemPool? cache = null,
        IEnumerable<IExpressionFunctionProvider>? providers = null)
    {
        _cache = cache;
        RegisterBuiltInFunctions();

        if (providers is not null)
        {
            foreach (var provider in providers)
                RegisterProvider(provider);
        }
    }

    public virtual object? Evaluate(Expression expression, IDictionary<string, object?>? values = null)
    {
        ArgumentNullException.ThrowIfNull(expression);

        var vars = NormalizeValues(values);
        var parsed = Parse(expression, vars.Keys);
        var functions = GetFunctionsSnapshot();

        try
        {
            return parsed.Nodes.Evaluate(functions, vars);
        }
        catch (System.Exception ex) when (ex is not IExpressionLanguageException)
        {
            throw new ExpressionLanguageException($"Failed to evaluate expression \"{expression}\": {ex.Message}", ex);
        }
    }

    public virtual object? Evaluate(string expression, IDictionary<string, object?>? variables = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return Evaluate(new Expression(expression), variables);
    }

    public virtual bool EvaluateBool(string expression, IDictionary<string, object?>? variables = null)
        => ExpressionRuntime.ToBoolean(Evaluate(expression, variables));

    public virtual string Compile(Expression expression, IEnumerable<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        var parsed = Parse(expression, names);
        var compiler = new Compiler(GetFunctionsSnapshot());
        return compiler.Compile(parsed.Nodes).GetSource();
    }

    public virtual string Compile(string expression, IEnumerable<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return Compile(new Expression(expression), names);
    }

    public virtual void Lint(Expression expression, IEnumerable<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        if (expression is ParsedExpression)
            return;

        var lexer = new Lexer();
        var parser = new Parser(GetFunctionsSnapshot());
        parser.Parse(lexer.Tokenize(expression.ToString()), names);
    }

    public virtual void Lint(string expression, IEnumerable<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        Lint(new Expression(expression), names);
    }

    public virtual ParsedExpression Parse(Expression expression, IEnumerable<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(expression);

        if (expression is ParsedExpression alreadyParsed)
            return alreadyParsed;

        var nameList = names?.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
        var cacheKey = BuildCacheKey(expression.ToString(), nameList);

        if (_memoryCache.TryGetValue(cacheKey, out var cached))
            return cached;

        if (_cache is not null)
        {
            var poolKey = ComputeSafeCacheKey(cacheKey);
            var item = _cache.GetItem(poolKey);
            if (item.IsHit && item.Get() is ParsedExpression poolParsed)
            {
                _memoryCache[cacheKey] = poolParsed;
                return poolParsed;
            }

            var parsed = ParseUncached(expression, nameList);
            item.Set(parsed);
            _cache.Save(item);
            _memoryCache[cacheKey] = parsed;
            return parsed;
        }

        return _memoryCache.GetOrAdd(cacheKey, _ => ParseUncached(expression, nameList));
    }

    public virtual ParsedExpression Parse(string expression, IEnumerable<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return Parse(new Expression(expression), names);
    }

    public void Register(
        string name,
        Func<IReadOnlyDictionary<string, object?>, object?[], string> compiler,
        Func<IReadOnlyDictionary<string, object?>, object?[], object?> evaluator)
    {
        RegisterFunction(new ExpressionFunction(name, compiler, evaluator));
    }

    public void RegisterFunction(string name, Func<object?[], object?> implementation)
    {
        RegisterFunction(new ExpressionFunction(name, implementation));
    }

    public void RegisterFunction(ExpressionFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);

        lock (_functionsLock)
        {
            var copy = new Dictionary<string, ExpressionFunction>(_functions, StringComparer.OrdinalIgnoreCase)
            {
                [function.Name] = function
            };
            _functions = copy;
        }

        _memoryCache.Clear();
    }

    public void RegisterProvider(IExpressionFunctionProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        lock (_functionsLock)
        {
            var copy = new Dictionary<string, ExpressionFunction>(_functions, StringComparer.OrdinalIgnoreCase);
            foreach (var fn in provider.GetFunctions())
            {
                ArgumentNullException.ThrowIfNull(fn);
                copy[fn.Name] = fn;
            }
            _functions = copy;
        }

        _memoryCache.Clear();
    }

    private ParsedExpression ParseUncached(Expression expression, IEnumerable<string>? names)
    {
        var source = expression is SerializedParsedExpression
            ? expression.ToString()
            : expression.ToString();

        var lexer = new Lexer();
        var parser = new Parser(GetFunctionsSnapshot());
        var nodes = parser.Parse(lexer.Tokenize(source), names);
        return new ParsedExpression(source, nodes);
    }

    private IReadOnlyDictionary<string, ExpressionFunction> GetFunctionsSnapshot()
        => Volatile.Read(ref _functions);

    private static Dictionary<string, object?> NormalizeValues(IDictionary<string, object?>? values)
    {
        if (values is null)
            return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (values is Dictionary<string, object?> dict && dict.Comparer.Equals(StringComparer.OrdinalIgnoreCase))
            return dict;

        return new Dictionary<string, object?>(values, StringComparer.OrdinalIgnoreCase);
    }

    private static string BuildCacheKey(string expression, string[]? names)
        => names is null ? $"{expression}//*" : $"{expression}//{string.Join('|', names)}";

    private static string ComputeSafeCacheKey(string rawKey)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawKey));
        return "expr_" + Convert.ToHexString(hash);
    }

    private void RegisterBuiltInFunctions()
    {
        var builtIns = new Dictionary<string, ExpressionFunction>(StringComparer.OrdinalIgnoreCase)
        {
            ["min"] = new("min", (_, args) => $"Math.Min({string.Join(", ", args)})", (_, args) =>
            {
                if (args.Length == 0) throw new ExpressionLanguageException("min() expects at least 1 argument.");
                var items = FlattenArgs(args).Select(a => ExpressionRuntime.ToDecimal(a)).ToArray();
                return items.Min();
            }),
            ["max"] = new("max", (_, args) => $"Math.Max({string.Join(", ", args)})", (_, args) =>
            {
                if (args.Length == 0) throw new ExpressionLanguageException("max() expects at least 1 argument.");
                var items = FlattenArgs(args).Select(a => ExpressionRuntime.ToDecimal(a)).ToArray();
                return items.Max();
            }),
            ["abs"] = new("abs", (_, args) => $"Math.Abs({args[0]})", (_, args) =>
            {
                RequireArgCount("abs", args, 1);
                return Math.Abs(ExpressionRuntime.ToDecimal(args[0]));
            }),
            ["round"] = new("round", (_, args) => args.Length > 1 ? $"Math.Round({args[0]}, {args[1]})" : $"Math.Round({args[0]})", (_, args) =>
            {
                if (args.Length is < 1 or > 2) throw new ExpressionLanguageException("round() expects 1 or 2 arguments.");
                var value = ExpressionRuntime.ToDecimal(args[0]);
                var precision = args.Length == 2 ? Convert.ToInt32(ExpressionRuntime.ToDecimal(args[1])) : 0;
                return Math.Round(value, precision, MidpointRounding.AwayFromZero);
            }),
            ["floor"] = new("floor", (_, args) => $"Math.Floor({args[0]})", (_, args) =>
            {
                RequireArgCount("floor", args, 1);
                return Math.Floor(ExpressionRuntime.ToDecimal(args[0]));
            }),
            ["ceil"] = new("ceil", (_, args) => $"Math.Ceiling({args[0]})", (_, args) =>
            {
                RequireArgCount("ceil", args, 1);
                return Math.Ceiling(ExpressionRuntime.ToDecimal(args[0]));
            }),
            ["strlen"] = new("strlen", (_, args) => $"({args[0]}).Length", (_, args) =>
            {
                RequireArgCount("strlen", args, 1);
                return (decimal)(Convert.ToString(args[0], CultureInfo.InvariantCulture)?.Length ?? 0);
            }),
            ["lower"] = new("lower", (_, args) => $"({args[0]}).ToLowerInvariant()", (_, args) =>
            {
                RequireArgCount("lower", args, 1);
                return Convert.ToString(args[0], CultureInfo.InvariantCulture)?.ToLowerInvariant() ?? string.Empty;
            }),
            ["upper"] = new("upper", (_, args) => $"({args[0]}).ToUpperInvariant()", (_, args) =>
            {
                RequireArgCount("upper", args, 1);
                return Convert.ToString(args[0], CultureInfo.InvariantCulture)?.ToUpperInvariant() ?? string.Empty;
            }),
            ["trim"] = new("trim", (_, args) => $"({args[0]}).Trim()", (_, args) =>
            {
                if (args.Length is < 1 or > 2) throw new ExpressionLanguageException("trim() expects 1 or 2 arguments.");
                var str = Convert.ToString(args[0], CultureInfo.InvariantCulture) ?? string.Empty;
                if (args.Length == 2 && args[1] is string trimChars)
                    return str.Trim(trimChars.ToCharArray());
                return str.Trim();
            }),
            ["contains"] = new("contains", (_, args) => $"({args[0]}).Contains({args[1]})", (_, args) =>
            {
                RequireArgCount("contains", args, 2);
                var haystack = Convert.ToString(args[0], CultureInfo.InvariantCulture) ?? string.Empty;
                var needle = Convert.ToString(args[1], CultureInfo.InvariantCulture) ?? string.Empty;
                return haystack.Contains(needle, StringComparison.Ordinal);
            }),
            ["starts_with"] = new("starts_with", (_, args) => $"({args[0]}).StartsWith({args[1]})", (_, args) =>
            {
                RequireArgCount("starts_with", args, 2);
                var haystack = Convert.ToString(args[0], CultureInfo.InvariantCulture) ?? string.Empty;
                var prefix = Convert.ToString(args[1], CultureInfo.InvariantCulture) ?? string.Empty;
                return haystack.StartsWith(prefix, StringComparison.Ordinal);
            }),
            ["ends_with"] = new("ends_with", (_, args) => $"({args[0]}).EndsWith({args[1]})", (_, args) =>
            {
                RequireArgCount("ends_with", args, 2);
                var haystack = Convert.ToString(args[0], CultureInfo.InvariantCulture) ?? string.Empty;
                var suffix = Convert.ToString(args[1], CultureInfo.InvariantCulture) ?? string.Empty;
                return haystack.EndsWith(suffix, StringComparison.Ordinal);
            }),
            ["matches"] = new("matches", (_, args) => $"Regex.IsMatch({args[0]}, {args[1]})", (_, args) =>
            {
                RequireArgCount("matches", args, 2);
                var subject = Convert.ToString(args[0], CultureInfo.InvariantCulture) ?? string.Empty;
                var pattern = Convert.ToString(args[1], CultureInfo.InvariantCulture) ?? string.Empty;
                return Regex.IsMatch(subject, pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
            }),
            ["join"] = new("join", (_, args) => $"string.Join({(args.Length > 1 ? args[1] : "\"\"")}, {args[0]})", (_, args) =>
            {
                if (args.Length is < 1 or > 2) throw new ExpressionLanguageException("join() expects 1 or 2 arguments.");
                var separator = args.Length == 2 ? Convert.ToString(args[1], CultureInfo.InvariantCulture) ?? string.Empty : string.Empty;
                if (args[0] is IEnumerable items and not string)
                    return string.Join(separator, items.Cast<object?>().Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)));
                return Convert.ToString(args[0], CultureInfo.InvariantCulture) ?? string.Empty;
            }),
            ["split"] = new("split", (_, args) => $"({args[0]}).Split({args[1]})", (_, args) =>
            {
                RequireArgCount("split", args, 2);
                var str = Convert.ToString(args[0], CultureInfo.InvariantCulture) ?? string.Empty;
                var sep = Convert.ToString(args[1], CultureInfo.InvariantCulture) ?? string.Empty;
                return str.Split(sep, StringSplitOptions.None).Cast<object?>().ToList();
            }),
            ["count"] = new("count", (_, args) => $"({args[0]}).Count()", (_, args) =>
            {
                RequireArgCount("count", args, 1);
                return args[0] switch
                {
                    null => 0m,
                    string s => (decimal)s.Length,
                    ICollection col => (decimal)col.Count,
                    IEnumerable en => (decimal)en.Cast<object?>().Count(),
                    _ => throw new ExpressionLanguageException($"count() cannot count elements of type '{args[0]!.GetType().Name}'.")
                };
            }),
            ["empty"] = new("empty", (_, args) => $"string.IsNullOrEmpty({args[0]})", (_, args) =>
            {
                RequireArgCount("empty", args, 1);
                return !ExpressionRuntime.ToBoolean(args[0]);
            })
        };

        _functions = builtIns;
    }

    private static IEnumerable<object?> FlattenArgs(object?[] args)
    {
        if (args.Length == 1 && args[0] is IEnumerable enumerable and not string)
            return enumerable.Cast<object?>();
        return args;
    }

    private static void RequireArgCount(string name, object?[] args, int expected)
    {
        if (args.Length != expected)
            throw new ExpressionLanguageException($"{name}() expects {expected} argument(s), got {args.Length}.");
    }
}
