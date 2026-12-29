using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class EqualToValidator : ConstraintValidator<EqualTo>
{
    public override void Validate(object? value, EqualTo constraint)
    {
        if (!ComparisonHelper.AreEqual(value, constraint.Value))
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(value))
                .SetParameter("{{ compared_value }}", FormatValue(constraint.Value))
                .SetCode(EqualTo.NotEqualError)
                .AddViolation();
        }
    }
}