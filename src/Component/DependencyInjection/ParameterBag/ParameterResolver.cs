using Orchestra.Component.DependencyInjection.Exception;

namespace Orchestra.Component.DependencyInjection;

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
    {
        if (input.StartsWith(ParameterPlaceholders.EnvPrefix, StringComparison.Ordinal)
            && input.EndsWith(ParameterPlaceholders.EnvSuffix, StringComparison.Ordinal))
        {
            var envName = input[ParameterPlaceholders.EnvPrefix.Length..^ParameterPlaceholders.EnvSuffix.Length];
            return Environment.GetEnvironmentVariable(envName)
                   ?? throw new EnvVarNotFoundException(envName);
        }

        if (input.Length >= 3
            && input.StartsWith(ParameterPlaceholders.ParamPrefix, StringComparison.Ordinal)
            && input.EndsWith(ParameterPlaceholders.ParamSuffix, StringComparison.Ordinal))
        {
            var paramName = input[1..^1];
            return getParameter(paramName);
        }

        return input;
    }
}