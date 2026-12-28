namespace Orchestra.Component.DependencyInjection.Scope;

public interface IServiceScopeFactory
{
    IServiceScope CreateScope();
}