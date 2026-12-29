using Orchestra.Component.Validator.Mapping;
using Orchestra.Component.Validator.Validator;
using Orchestra.Contracts.Validator;

namespace Orchestra.Component.Validator;

public sealed class ValidatorBuilder(IServiceProvider? serviceProvider = null) : IValidatorBuilder
{
    private readonly ConstraintValidatorFactory _factory = new(serviceProvider);
    private IMetadataFactory _metadataFactory = new LazyLoadingMetadataFactory();

    public IValidatorBuilder AddConstraintValidator(Type constraintType, IConstraintValidator validator)
    {
        _factory.Register(constraintType, validator);
        return this;
    }

    public ValidatorBuilder SetMetadataFactory(IMetadataFactory metadataFactory)
    {
        ArgumentNullException.ThrowIfNull(metadataFactory);
        _metadataFactory = metadataFactory;
        return this;
    }

    public ValidatorBuilder AddExtension(IValidatorExtension extension)
    {
        ArgumentNullException.ThrowIfNull(extension);
        extension.Extend(this);
        return this;
    }

    public IValidator GetValidator() => new RecursiveValidator(_factory, _metadataFactory);
}