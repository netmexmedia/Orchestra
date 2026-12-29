namespace Orchestra.Component.Validator.Mapping;

public interface IMetadataFactory
{
    ClassMetadata GetMetadataFor(Type type);
    bool HasMetadataFor(Type type);
}