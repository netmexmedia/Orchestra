using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class IsFalseValidator : ConstraintValidator<IsFalse>
{
    public override void Validate(object? value, IsFalse constraint)
    {
        if (value is null)
            return;

        if (value is not bool flag)
            throw new UnexpectedTypeException(value, nameof(Boolean));

        if (flag)
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(flag))
                .SetCode(IsFalse.NotFalseError)
                .AddViolation();
        }
    }
}