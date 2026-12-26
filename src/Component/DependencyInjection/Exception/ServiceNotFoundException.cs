namespace Orchestra.Component.DependencyInjection.Exception;

public class ServiceNotFoundException : InvalidOperationException, IDependencyInjectionException
{
    public Type ServiceType { get; }

    public ServiceNotFoundException(Type serviceType)
        : base($"Service \"{serviceType.FullName}\" is not registered in the Orchestra container.")
    {
        ServiceType = serviceType;
    }

    public ServiceNotFoundException(Type serviceType, string message)
        : base(message)
    {
        ServiceType = serviceType;
    }
}