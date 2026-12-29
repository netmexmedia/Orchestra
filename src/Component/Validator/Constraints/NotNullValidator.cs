using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class NotNullValidator : ConstraintValidator<NotNull>
{
    public override void Validate(object? value, NotNull constraint)
    {
        if (value is null)
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(null))
                .SetCode(NotNull.IsNullError)
                .AddViolation();
        }
    }
}