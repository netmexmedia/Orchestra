using System.ComponentModel.DataAnnotations;
using Orchestra.Contracts.Validator;

namespace Orchestra.Component.Validator;

public class DataAnnotationsValidator : IValidator
{
    public IReadOnlyList<ConstraintViolation> Validate(object target)
    {
        var context = new ValidationContext(target);
        var results = new List<ValidationResult>();

        // Qualify Validator so it doesn't collide with the Orchestra.Component.Validator namespace
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            target, context, results, validateAllProperties: true);

        var violations = new List<ConstraintViolation>();

        foreach (var result in results)
        {
            var members = result.MemberNames.Any() ? result.MemberNames : [string.Empty];
            foreach (var member in members)
            {
                var propInfo = target.GetType().GetProperty(member);
                var invalidValue = propInfo?.GetValue(target);
                violations.Add(new ConstraintViolation(
                    ToCamelCase(member),
                    result.ErrorMessage ?? "Invalid value.",
                    invalidValue));
            }
        }

        return violations;
    }

    private static string ToCamelCase(string name)
        => string.IsNullOrEmpty(name) || char.IsLower(name[0])
            ? name
            : char.ToLowerInvariant(name[0]) + name[1..];
}