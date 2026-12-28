using Orchestra.Component.Config.Exception;

namespace Orchestra.Component.Config.Definition;

public class ScalarNodeDefinition(string name, NodeDefinition? parent = null) : NodeDefinition(name, parent)
{
    internal override object? Merge(object? left, object? right, string path) => right;

    internal override object? FinalizeValue(object? value, bool hasValue, string path)
    {
        if (!hasValue)
        {
            if (Required)
                throw new InvalidConfigurationException(path, $"The child config \"{Name}\" must be configured.");

            if (!HasDefaultValue)
                return null;

            value = Default;
        }

        value = ApplySpecialValueReplacements(value);
        value = ResolveScalarEnvString(value);

        if (value is IDictionary<string, object?> || value is IList<object?>)
            throw new InvalidConfigurationException(path, $"Expected scalar value, got {value.GetType().Name}.");

        if (NotEmpty && (value is null || (value is string s && string.IsNullOrWhiteSpace(s))))
            throw new InvalidConfigurationException(path, $"The path \"{path}\" cannot contain an empty value.");

        return ApplyValidationRules(value, path);
    }
}