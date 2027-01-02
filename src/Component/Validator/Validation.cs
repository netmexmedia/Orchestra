using Orchestra.Component.Validator.Validator;
using Orchestra.Contracts.Validator;

namespace Orchestra.Component.Validator;

public static class Validation
{
    public static IValidator CreateValidator(IServiceProvider? serviceProvider = null)
        => new RecursiveValidator(new ConstraintValidatorFactory(serviceProvider));

    public static ValidatorBuilder CreateValidatorBuilder(IServiceProvider? serviceProvider = null)
        => new(serviceProvider);
}