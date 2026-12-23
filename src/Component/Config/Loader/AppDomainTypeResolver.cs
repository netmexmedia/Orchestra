namespace Orchestra.Component.Config.Loader;

public sealed class AppDomainTypeResolver : ITypeResolver
{
    public Type? Resolve(string fullTypeName)
        => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(fullTypeName, throwOnError: false))
            .FirstOrDefault(t => t is not null);
}