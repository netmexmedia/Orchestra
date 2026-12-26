namespace Orchestra.Component.DependencyInjection.Exception;

public class AutowireException : InvalidOperationException, IDependencyInjectionException
{
    public Type ImplementationType { get; }

    public AutowireException(Type implementationType, string message)
        : base(message)
    {
        ImplementationType = implementationType;
    }
}