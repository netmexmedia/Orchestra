using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Validator;

public interface IConstraintValidatorFactory
{
    IConstraintValidator GetInstance(Constraint constraint);
}