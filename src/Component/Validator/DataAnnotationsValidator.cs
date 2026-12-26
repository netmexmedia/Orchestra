using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Orchestra.Contracts.Validator;

namespace Orchestra.Component.Validator;

public class DataAnnotationsValidator : IValidator
{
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
                    ? targetType.GetProperty(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                    : null;

                var invalidValue = propInfo?.GetValue(target);
                violations.Add(new ConstraintViolation(
                    ToCamelCase(member),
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

    private static string ToCamelCase(string name)
        => string.IsNullOrEmpty(name) || char.IsLower(name[0])
            ? name
            : char.ToLowerInvariant(name[0]) + name[1..];
}