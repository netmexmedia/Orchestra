namespace Orchestra.Component.Serializer.Mapping;

public interface IClassMetadataFactory
{
    ClassMetadata GetMetadataFor(Type type);

    bool HasMetadataFor(Type type);
}