using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Contracts.Validator;

public interface IValidator
{
    IReadOnlyList<ConstraintViolation> Validate(object target);

    IReadOnlyList<ConstraintViolation> Validate(object target, IEnumerable<string>? groups)
        => Validate(target);

    IReadOnlyList<ConstraintViolation> Validate(object target, GroupSequence sequence)
        => Validate(target);

    IReadOnlyList<ConstraintViolation> ValidateProperty(object target, string propertyName, IEnumerable<string>? groups = null)
        => throw new NotSupportedException("Property-level validation is not supported by this validator.");

    IReadOnlyList<ConstraintViolation> ValidatePropertyValue(Type targetType, string propertyName, object? value, IEnumerable<string>? groups = null)
        => throw new NotSupportedException("Property-value validation is not supported by this validator.");

    IReadOnlyList<ConstraintViolation> ValidateValue(object? value, IEnumerable<Constraint> constraints, IEnumerable<string>? groups = null)
        => throw new NotSupportedException("Value-level validation is not supported by this validator.");
}