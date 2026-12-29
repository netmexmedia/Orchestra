namespace Orchestra.Contracts.Validator;

public interface IValidatorExtension
{
    void Extend(IValidatorBuilder builder);
}