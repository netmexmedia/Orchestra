namespace Orchestra.Contracts.Validator;

public class ValidationFailedException(IReadOnlyList<ConstraintViolation> violations)
    : Exception("Validation failed.")
{
    public IReadOnlyList<ConstraintViolation> Violations { get; } = violations;
}