namespace Orchestra.Contracts.Config;

public interface ITypeResolver
{
    Type? Resolve(string fullTypeName);
}