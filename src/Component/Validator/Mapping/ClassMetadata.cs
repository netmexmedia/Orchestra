using System.Reflection;
using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Mapping;

public sealed class ClassMetadata
{
    public Type TargetType { get; }
    public IReadOnlyList<Constraint> Constraints { get; }
    public IReadOnlyDictionary<string, PropertyMetadata> Properties { get; }

    public ClassMetadata(Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        TargetType = targetType;
        Constraints = targetType.GetCustomAttributes<Constraint>(inherit: true).ToList();

        var props = new Dictionary<string, PropertyMetadata>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in targetType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.GetIndexParameters().Length > 0)
                continue;

            props[prop.Name] = new PropertyMetadata(prop);
        }

        Properties = props;
    }
}