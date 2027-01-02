namespace Orchestra.Contracts.Validator;

public interface IConstraintViolationBuilder
{
    IConstraintViolationBuilder AtPath(string path);
    IConstraintViolationBuilder SetParameter(string key, object? value);
    IConstraintViolationBuilder SetCode(string? code);
    IConstraintViolationBuilder SetInvalidValue(object? invalidValue);
    void AddViolation();
}