using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Orchestra.Component.Validator.Context;
using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Exception;

namespace Orchestra.Component.Validator;

public class DataAnnotationsValidator : IValidator
{
    private static readonly ConcurrentDictionary<(Type Type, string Property), PropertyInfo?> PropertyCache = new();

    public IReadOnlyList<ConstraintViolation> Validate(object target)
    {
        ArgumentNullException.ThrowIfNull(target);

        var context = new ValidationContext(target);
        var results = new List<ValidationResult>();

        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            target, context, results, validateAllProperties: true);

        var violations = new List<ConstraintViolation>();
        var targetType = target.GetType();

        foreach (var result in results)
        {
            var members = result.MemberNames.Any() ? result.MemberNames : [string.Empty];
            foreach (var member in members)
            {
                var propInfo = !string.IsNullOrEmpty(member)
                    ? PropertyCache.GetOrAdd((targetType, member), static key =>
                        key.Type.GetProperty(key.Property, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                    : null;

                var invalidValue = propInfo?.GetValue(target);
                violations.Add(new ConstraintViolation(
                    PropertyPath.ToCamelCase(member),
                    result.ErrorMessage ?? ValidatorConstants.DefaultErrorMessage,
                    invalidValue));
            }
        }

        return violations;
    }

    public void ValidateAndThrow(object target)
    {
        var violations = Validate(target);
        if (violations.Count > 0)
            throw new ValidationFailedException(violations);
    }
}