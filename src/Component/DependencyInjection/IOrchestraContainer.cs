namespace Orchestra.Component.DependencyInjection;

public interface IOrchestraContainer
{
    T Get<T>() where T : notnull;
    object Get(Type serviceType);
    bool Has(Type serviceType);
}

public interface ICompilerPass
{
    void Process(ContainerBuilder builder);
}