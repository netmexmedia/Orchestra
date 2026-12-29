using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Contracts.Validator;

public interface IConstraintValidator
{
    void Initialize(IExecutionContext context);
    void Validate(object? value, Constraint constraint);
}