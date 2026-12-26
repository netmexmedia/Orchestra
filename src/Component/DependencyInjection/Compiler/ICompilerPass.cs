namespace Orchestra.Component.DependencyInjection.Compiler;

public interface ICompilerPass
{
    void Process(ContainerBuilder builder);
}