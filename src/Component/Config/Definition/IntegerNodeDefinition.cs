using System.Globalization;
using Orchestra.Component.Config.Exception;

namespace Orchestra.Component.Config.Definition;

public class IntegerNodeDefinition(string name, NodeDefinition? parent = null) : ScalarNodeDefinition(name, parent)
{
    public int? MinValue { get; private set; }
    public int? MaxValue { get; private set; }

    public IntegerNodeDefinition Min(int min)
    {
        MinValue = min;
        return this;
    }

    public IntegerNodeDefinition Max(int max)
    {
        MaxValue = max;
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

        if (value is null)
        {
            if (NotEmpty)
                throw new InvalidConfigurationException(path, $"The path \"{path}\" cannot contain an empty value.");

            return ApplyValidationRules(null, path);
        }

        int parsed = value switch
        {
            int i => i,
            long l when l is >= int.MinValue and <= int.MaxValue => (int)l,
            string s when int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedInt) => parsedInt,
            _ => throw new InvalidConfigurationException(path, $"Expected int, got \"{value}\" ({value.GetType().Name}).")
        };

        if (MinValue.HasValue && parsed < MinValue.Value)
            throw new InvalidConfigurationException(path, $"The value {parsed} is too small. Should be greater than or equal to {MinValue.Value}.");

        if (MaxValue.HasValue && parsed > MaxValue.Value)
            throw new InvalidConfigurationException(path, $"The value {parsed} is too big. Should be less than or equal to {MaxValue.Value}.");

        return ApplyValidationRules(parsed, path);
    }
}
