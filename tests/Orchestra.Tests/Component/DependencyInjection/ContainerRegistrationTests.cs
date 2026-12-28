using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Exception;
using Xunit;

namespace Orchestra.Tests.Component.DependencyInjection;

public sealed class ContainerRegistrationTests
{
    public interface IGreeter { string Greet(); }
    public sealed class SimpleGreeter : IGreeter { public string Greet() => "Hello"; }
    public sealed class AltGreeter : IGreeter { public string Greet() => "Hi"; }
    public sealed class PrefixGreeter(IGreeter inner, string prefix) : IGreeter
    {
        public string Greet() => $"{prefix} {inner.Greet()}";
    }

    private sealed class NoPublicCtor { private NoPublicCtor() { } }

    [Fact]
    public void Register_Singleton_ReturnsSameInstance()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, SimpleGreeter>(ServiceLifetime.Singleton);
        container.Compile();

        var first = container.Get<IGreeter>();
        var second = container.Get<IGreeter>();

        Assert.Same(first, second);
        Assert.Equal("Hello", first.Greet());
    }

    [Fact]
    public void Register_Transient_ReturnsNewInstanceEachTime()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, SimpleGreeter>(ServiceLifetime.Transient);
        container.Compile();

        Assert.NotSame(container.Get<IGreeter>(), container.Get<IGreeter>());
    }

    [Fact]
    public void TryRegister_DoesNotOverwriteExistingRegistration()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, SimpleGreeter>();
        var skipped = container.TryRegister<IGreeter, AltGreeter>();
        container.Compile();

        Assert.Null(skipped);
        Assert.Equal("Hello", container.Get<IGreeter>().Greet());
    }

    [Fact]
    public void SetAlias_ResolvesTargetService()
    {
        var container = new ContainerBuilder();
        container.Register<SimpleGreeter>();
        container.SetAlias(typeof(IGreeter), typeof(SimpleGreeter));
        container.Compile();

        Assert.Same(container.Get<SimpleGreeter>(), container.Get<IGreeter>());
    }

    [Fact]
    public void Decorate_AppliesDecoratorsInDescendingPriorityOrder()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, SimpleGreeter>();
        container.Decorate<IGreeter>((inner, _) => new PrefixGreeter(inner, "[Low]"), priority: 10);
        container.Decorate<IGreeter>((inner, _) => new PrefixGreeter(inner, "[High]"), priority: 100);
        container.Compile();

        Assert.Equal("[High] [Low] Hello", container.Get<IGreeter>().Greet());
    }

    [Fact]
    public void Compile_PreventsFurtherContainerMutations()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, SimpleGreeter>();
        container.Compile();

        Assert.Throws<InvalidOperationException>(() => container.Register<AltGreeter>());
        Assert.Throws<InvalidOperationException>(() => container.SetParameter("key", "value"));
    }

    [Fact]
    public void MissingService_MissingParameter_AndNoPublicCtor_ThrowTypedExceptions()
    {
        var container = new ContainerBuilder();
        container.Register<NoPublicCtor>();

        Assert.IsAssignableFrom<IDependencyInjectionException>(
            Assert.Throws<ServiceNotFoundException>(() => container.Get<IGreeter>()));

        Assert.IsAssignableFrom<IDependencyInjectionException>(
            Assert.Throws<ParameterNotFoundException>(() => container.GetParameter("missing.param")));

        Assert.IsAssignableFrom<IDependencyInjectionException>(
            Assert.Throws<AutowireException>(() => container.Get<NoPublicCtor>()));
    }
}
