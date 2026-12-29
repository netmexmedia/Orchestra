using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class BlankValidator : ConstraintValidator<Blank>
{
    public override void Validate(object? value, Blank constraint)
    {
        if (value is null || (value is string s && s.Length == 0))
            return;

        Context.BuildViolation(constraint.Message)
            .SetParameter("{{ value }}", FormatValue(value))
            .SetCode(Blank.NotBlankError)
            .AddViolation();
    }
}