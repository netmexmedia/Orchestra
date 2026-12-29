using System.Collections.Concurrent;
using Orchestra.Component.Validator.Exception;
using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Validator;

public sealed class ConstraintValidatorFactory(IServiceProvider? serviceProvider = null) : IConstraintValidatorFactory
{
    private readonly ConcurrentDictionary<Type, IConstraintValidator> _validators = new();

    public void Register(Type validatorType, IConstraintValidator validator)
    {
        ArgumentNullException.ThrowIfNull(validatorType);
        ArgumentNullException.ThrowIfNull(validator);
        _validators[validatorType] = validator;
    }

    public IConstraintValidator GetInstance(Constraint constraint)
    {
        ArgumentNullException.ThrowIfNull(constraint);
        var validatorType = constraint.ValidatedBy;

        if (!typeof(IConstraintValidator).IsAssignableFrom(validatorType))
            throw new ConstraintDefinitionException($"Validator class \"{validatorType.FullName}\" must implement {nameof(IConstraintValidator)}.");

        return _validators.GetOrAdd(validatorType, static (type, sp) =>
        {
            if (sp?.GetService(type) is IConstraintValidator resolved)
                return resolved;

            try
            {
                return (IConstraintValidator)(Activator.CreateInstance(type)
                                              ?? throw new ConstraintDefinitionException($"Could not instantiate validator \"{type.FullName}\"."));
            }
            catch (System.Exception ex) when (ex is not ConstraintDefinitionException)
            {
                throw new ConstraintDefinitionException($"Could not instantiate validator \"{type.FullName}\": {ex.Message}", ex);
            }
        }, serviceProvider);
    }
}