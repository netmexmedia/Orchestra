namespace Orchestra.Contracts.Validator;

public interface IValidatorBuilder
{
    IValidatorBuilder AddConstraintValidator(Type constraintType, IConstraintValidator validator);
    IValidator GetValidator();
}