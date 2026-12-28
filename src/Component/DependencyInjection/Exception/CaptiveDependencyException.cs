namespace Orchestra.Component.DependencyInjection.Exception;

public class CaptiveDependencyException : InvalidOperationException, IDependencyInjectionException
{
    public Type ConsumerType { get; }
    public Type ScopedServiceType { get; }

    public CaptiveDependencyException(Type consumerType, Type scopedServiceType)
        : base($"Cannot resolve scoped service \"{scopedServiceType.FullName}\" from singleton \"{consumerType.FullName}\".")
    {
        ConsumerType = consumerType;
        ScopedServiceType = scopedServiceType;
    }

    public CaptiveDependencyException(Type scopedServiceType)
        : base($"Cannot resolve scoped service \"{scopedServiceType.FullName}\" from the root container. Create an IServiceScope first.")
    {
        ConsumerType = typeof(ContainerBuilder);
        ScopedServiceType = scopedServiceType;
    }
}