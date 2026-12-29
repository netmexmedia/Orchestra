using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class IsTrueValidator : ConstraintValidator<IsTrue>
{
    public override void Validate(object? value, IsTrue constraint)
    {
        if (value is null)
            return;

        if (value is not bool flag)
            throw new UnexpectedTypeException(value, nameof(Boolean));

        if (!flag)
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(flag))
                .SetCode(IsTrue.NotTrueError)
                .AddViolation();
        }
    }
}