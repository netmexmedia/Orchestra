using System.Globalization;
using Orchestra.Component.Config.Exception;

namespace Orchestra.Component.Config.Definition;

public class FloatNodeDefinition(string name, NodeDefinition? parent = null) : ScalarNodeDefinition(name, parent)
{
    public double? MinValue { get; private set; }
    public double? MaxValue { get; private set; }

    public FloatNodeDefinition Min(double min)
    {
        MinValue = min;
        return this;
    }

    public FloatNodeDefinition Max(double max)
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

        double parsed = value switch
        {
            double d => d,
            float f => f,
            int i => i,
            long l => l,
            decimal dec => (double)dec,
            string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedDouble) => parsedDouble,
            _ => throw new InvalidConfigurationException(path, $"Expected float, got \"{value}\" ({value.GetType().Name}).")
        };

        if (MinValue.HasValue && parsed < MinValue.Value)
            throw new InvalidConfigurationException(path, $"The value {parsed} is too small. Should be greater than or equal to {MinValue.Value}.");

        if (MaxValue.HasValue && parsed > MaxValue.Value)
            throw new InvalidConfigurationException(path, $"The value {parsed} is too big. Should be less than or equal to {MaxValue.Value}.");

        return ApplyValidationRules(parsed, path);
    }
}
