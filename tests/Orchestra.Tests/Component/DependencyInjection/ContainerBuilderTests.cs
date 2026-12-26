using Orchestra.Component.DependencyInjection;

namespace Orchestra.Tests.Component.DependencyInjection;

public sealed class ContainerBuilderTests
{
    public interface IGreeter { string Greet(); }
    public sealed class DefaultGreeter : IGreeter { public string Greet() => "default"; }
    public sealed class CustomGreeter : IGreeter { public string Greet() => "custom"; }
    public sealed class UppercaseGreeterDecorator(IGreeter inner) : IGreeter { public string Greet() => inner.Greet().ToUpperInvariant(); }

    [Fact]
    public void TryRegister_DoesNotOverwriteExistingRegistration()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, CustomGreeter>();
        container.TryRegister<IGreeter, DefaultGreeter>();
        container.Compile();

        Assert.Equal("custom", container.Get<IGreeter>().Greet());
    }

    [Fact]
    public void Decorate_WrapsExistingService()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, DefaultGreeter>();
        container.Decorate<IGreeter>((inner, _) => new UppercaseGreeterDecorator(inner));
        container.Compile();

        Assert.Equal("DEFAULT", container.Get<IGreeter>().Greet());
    }
}