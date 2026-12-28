using Orchestra.Component.Config.Exception;

namespace Orchestra.Component.Config.Definition;

public class VariableNodeDefinition(string name, NodeDefinition? parent = null) : NodeDefinition(name, parent)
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

        if (value is string)
            value = ResolveTypedEnv(value);

        if (NotEmpty && value is null)
            throw new InvalidConfigurationException(path, $"The path \"{path}\" cannot contain an empty value.");

        return ApplyValidationRules(value, path);
    }
}