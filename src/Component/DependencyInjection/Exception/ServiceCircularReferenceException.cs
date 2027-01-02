namespace Orchestra.Component.DependencyInjection.Exception;

public class ServiceCircularReferenceException : InvalidOperationException, IDependencyInjectionException
{
    public Type ServiceType { get; }
    public IReadOnlyList<Type> Path { get; }

    public ServiceCircularReferenceException(Type serviceType)
        : this(serviceType, [serviceType])
    {
    }

    public ServiceCircularReferenceException(Type serviceType, IReadOnlyList<Type> path)
        : base($"Circular dependency detected while resolving \"{serviceType.FullName}\": {string.Join(" -> ", path.Select(t => t.Name))}.")
    {
        ServiceType = serviceType;
        Path = path;
    }
}