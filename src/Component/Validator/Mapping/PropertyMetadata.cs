using System.Reflection;
using Orchestra.Component.Validator.Constraints;
using Orchestra.Component.Validator.Context;
using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Mapping;

public sealed class PropertyMetadata
{
    public string Name { get; }
    public string CamelCaseName { get; }
    public PropertyInfo Property { get; }
    public IReadOnlyList<Constraint> Constraints { get; }
    public Valid? ValidConstraint { get; }

    public PropertyMetadata(PropertyInfo property)
    {
        Property = property;
        Name = property.Name;
        CamelCaseName = PropertyPath.ToCamelCase(property.Name);

        var allConstraints = property.GetCustomAttributes<Constraint>(inherit: true).ToList();
        ValidConstraint = allConstraints.OfType<Valid>().FirstOrDefault();
        Constraints = allConstraints.Where(c => c is not Valid).ToList();
    }

    public object? GetValue(object target) => Property.GetValue(target);
}