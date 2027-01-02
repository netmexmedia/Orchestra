using Orchestra.Component.Config.Exception;

namespace Orchestra.Component.Config.Definition;

public class BooleanNodeDefinition(string name, NodeDefinition? parent = null) : ScalarNodeDefinition(name, parent)
{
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

        if (value is null)
        {
            if (NotEmpty)
                throw new InvalidConfigurationException(path, $"The path \"{path}\" cannot contain an empty value.");

            return ApplyValidationRules(null, path);
        }

        bool parsed = value switch
        {
            bool b => b,
            int i when i is 0 or 1 => i == 1,
            long l when l is 0 or 1 => l == 1,
            string s when bool.TryParse(s, out var parsedBool) => parsedBool,
            string s when s.Trim().ToLowerInvariant() is "1" or "yes" or "on" => true,
            string s when s.Trim().ToLowerInvariant() is "0" or "no" or "off" => false,
            _ => throw new InvalidConfigurationException(path, $"Expected bool, got \"{value}\" ({value.GetType().Name}).")
        };

        return ApplyValidationRules(parsed, path);
    }
}