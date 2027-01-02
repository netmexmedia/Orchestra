using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class GreaterThanOrEqualValidator : ConstraintValidator<GreaterThanOrEqual>
{
    public override void Validate(object? value, GreaterThanOrEqual constraint)
    {
        if (value is null)
            return;

        if (!ComparisonHelper.TryCompare(value, constraint.Value, out var cmp) || cmp < 0)
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(value))
                .SetParameter("{{ compared_value }}", FormatValue(constraint.Value))
                .SetCode(GreaterThanOrEqual.TooLowError)
                .AddViolation();
        }
    }
}