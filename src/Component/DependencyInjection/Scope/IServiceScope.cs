namespace Orchestra.Component.DependencyInjection.Scope;

public interface IServiceScope : IDisposable, IAsyncDisposable
{
    IOrchestraContainer ServiceProvider { get; }
}