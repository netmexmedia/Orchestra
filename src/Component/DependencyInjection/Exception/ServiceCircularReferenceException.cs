namespace Orchestra.Component.DependencyInjection.Exception;

public class ServiceCircularReferenceException : InvalidOperationException, IDependencyInjectionException
{
    public Type ServiceType { get; }

    public ServiceCircularReferenceException(Type serviceType)
        : base($"Circular dependency detected while resolving \"{serviceType.FullName}\".")
    {
        ServiceType = serviceType;
    }
}