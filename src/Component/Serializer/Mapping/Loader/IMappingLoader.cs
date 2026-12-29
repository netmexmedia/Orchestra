namespace Orchestra.Component.Serializer.Mapping.Loader;

public interface IMappingLoader
{
    ClassMetadata LoadClassMetadata(Type type);
}