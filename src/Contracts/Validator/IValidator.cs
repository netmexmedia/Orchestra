namespace Orchestra.Contracts.Validator;

public interface IValidator
{
    IReadOnlyList<ConstraintViolation> Validate(object target);
}