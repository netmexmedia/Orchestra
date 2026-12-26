namespace Orchestra.Component.Config.Loader;

public interface ITypeResolver
{
    Type? Resolve(string fullTypeName);
}