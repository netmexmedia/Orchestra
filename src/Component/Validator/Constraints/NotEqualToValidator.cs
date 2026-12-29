using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class NotEqualToValidator : ConstraintValidator<NotEqualTo>
{
    public override void Validate(object? value, NotEqualTo constraint)
    {
        if (ComparisonHelper.AreEqual(value, constraint.Value))
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(value))
                .SetParameter("{{ compared_value }}", FormatValue(constraint.Value))
                .SetCode(NotEqualTo.IsEqualError)
                .AddViolation();
        }
    }
}