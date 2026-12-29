using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class ValidValidator : ConstraintValidator<Valid>
{
    public override void Validate(object? value, Valid constraint)
    {
        // Cascading validation is handled by RecursiveValidator when traversing object graphs.
    }
}