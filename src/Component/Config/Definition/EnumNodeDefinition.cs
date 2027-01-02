using Orchestra.Component.Config.Exception;

namespace Orchestra.Component.Config.Definition;

public class EnumNodeDefinition(string name, NodeDefinition? parent = null) : ScalarNodeDefinition(name, parent)
{
    private readonly List<object?> _allowedValues = [];

    public IReadOnlyList<object?> AllowedValues => _allowedValues;

    public EnumNodeDefinition Values(params object?[] values)
    {
        _allowedValues.Clear();
        _allowedValues.AddRange(values);
        return this;
    }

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

        if (value is null && NotEmpty)
            throw new InvalidConfigurationException(path, $"The path \"{path}\" cannot contain an empty value.");

        var matched = _allowedValues.Any(allowed =>
            Equals(allowed, value) ||
            (allowed is string aStr && value is string vStr && string.Equals(aStr, vStr, StringComparison.OrdinalIgnoreCase)));

        if (!matched)
        {
            var choices = string.Join(", ", _allowedValues.Select(v => $"\"{v}\""));
            throw new InvalidConfigurationException(
                path,
                $"The value \"{value}\" is not allowed for path \"{path}\". Permissible values: {choices}.");
        }

        return ApplyValidationRules(value, path);
    }
}