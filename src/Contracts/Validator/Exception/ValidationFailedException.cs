namespace Orchestra.Contracts.Validator.Exception;

public class ValidationFailedException(IReadOnlyList<ConstraintViolation> violations)
    : System.Exception("Validation failed.")
{
    public IReadOnlyList<ConstraintViolation> Violations { get; } = violations;
}