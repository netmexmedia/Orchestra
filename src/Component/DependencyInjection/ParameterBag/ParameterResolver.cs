using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Orchestra.Component.DependencyInjection.Exception;

namespace Orchestra.Component.DependencyInjection.ParameterBag;

internal static class ParameterResolver
{
    public static string NormalizeParameterName(string name)
    {
        if (name.Length >= 2
            && name.StartsWith(ParameterPlaceholders.ParamPrefix, StringComparison.Ordinal)
            && name.EndsWith(ParameterPlaceholders.ParamSuffix, StringComparison.Ordinal)
            && !name.StartsWith(ParameterPlaceholders.EnvPrefix, StringComparison.Ordinal))
        {
            return name[1..^1];
        }

        return name;
    }

    public static object? ResolvePlaceholders(string input, Func<string, object?> getParameter)
        => ResolvePlaceholdersCore(input, getParameter, ImmutableList<string>.Empty);

    internal static object? ResolvePlaceholdersCore(
        string input,
        Func<string, object?> getParameter,
        ImmutableList<string> resolvingStack)
    {
        if (string.IsNullOrEmpty(input) || !input.Contains('%', StringComparison.Ordinal))
            return input;

        // Exact single %env(VAR)% token preserves nullability/semantics
        if (IsSingleEnvToken(input))
        {
            var envName = input[ParameterPlaceholders.EnvPrefix.Length..^ParameterPlaceholders.EnvSuffix.Length];
            return ResolveEnvVar(envName);
        }

        // Exact single %param% token preserves the underlying typed object (e.g., int, bool, array)
        if (IsSingleParamToken(input))
        {
            var paramName = input[1..^1];
            return ResolveNamedParameter(paramName, getParameter, resolvingStack);
        }

        // Interpolated string containing one or more %param% / %env(VAR)% / %% escapes
        var sb = new StringBuilder(input.Length);
        var i = 0;
        while (i < input.Length)
        {
            if (input[i] != '%')
            {
                sb.Append(input[i]);
                i++;
                continue;
            }

            // Escaped literal %%
            if (i + 1 < input.Length && input[i + 1] == '%')
            {
                sb.Append('%');
                i += 2;
                continue;
            }

            if (input.AsSpan(i).StartsWith(ParameterPlaceholders.EnvPrefix, StringComparison.Ordinal))
            {
                var closeEnvIdx = input.IndexOf(ParameterPlaceholders.EnvSuffix, i + ParameterPlaceholders.EnvPrefix.Length, StringComparison.Ordinal);
                if (closeEnvIdx > 0)
                {
                    var envName = input[(i + ParameterPlaceholders.EnvPrefix.Length)..closeEnvIdx];
                    sb.Append(ResolveEnvVar(envName));
                    i = closeEnvIdx + ParameterPlaceholders.EnvSuffix.Length;
                    continue;
                }
            }

            var closePctIdx = input.IndexOf('%', i + 1);
            if (closePctIdx > i + 1)
            {
                var paramName = input[(i + 1)..closePctIdx];
                var resolved = ResolveNamedParameter(paramName, getParameter, resolvingStack);
                if (resolved is not null)
                    sb.Append(Convert.ToString(resolved, CultureInfo.InvariantCulture));
                i = closePctIdx + 1;
                continue;
            }

            sb.Append(input[i]);
            i++;
        }

        return sb.ToString();
    }

    private static bool IsSingleEnvToken(string input)
    {
        if (!input.StartsWith(ParameterPlaceholders.EnvPrefix, StringComparison.Ordinal)
            || !input.EndsWith(ParameterPlaceholders.EnvSuffix, StringComparison.Ordinal))
            return false;

        var inner = input[ParameterPlaceholders.EnvPrefix.Length..^ParameterPlaceholders.EnvSuffix.Length];
        return inner.Length > 0 && !inner.Contains('%', StringComparison.Ordinal);
    }

    private static bool IsSingleParamToken(string input)
    {
        if (input.Length < 3
            || input[0] != '%'
            || input[^1] != '%'
            || input.StartsWith(ParameterPlaceholders.EnvPrefix, StringComparison.Ordinal))
            return false;

        var inner = input[1..^1];
        return !inner.Contains('%', StringComparison.Ordinal);
    }

    private static string ResolveEnvVar(string envName)
        => Environment.GetEnvironmentVariable(envName)
           ?? throw new EnvVarNotFoundException(envName);

    private static object? ResolveNamedParameter(
        string paramName,
        Func<string, object?> getParameter,
        ImmutableList<string> resolvingStack)
    {
        var existingIndex = resolvingStack.FindIndex(p => string.Equals(p, paramName, StringComparison.OrdinalIgnoreCase));
        if (existingIndex >= 0)
        {
            var cycle = resolvingStack.Skip(existingIndex).Append(paramName).ToList();
            throw new ParameterCircularReferenceException(cycle);
        }

        var nextStack = resolvingStack.Add(paramName);
        var raw = getParameter(paramName);
        return raw is string str
            ? ResolvePlaceholdersCore(str, getParameter, nextStack)
            : raw;
    }
}
