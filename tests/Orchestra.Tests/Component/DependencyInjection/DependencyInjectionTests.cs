using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Contracts.Service;
using Xunit;

namespace Orchestra.Tests.Component.DependencyInjection;

public class DependencyInjectionTests
{
    private interface IGreeter { string Greet(); }
    private class SimpleGreeter : IGreeter { public string Greet() => "Hello"; }
    private class AltGreeter : IGreeter { public string Greet() => "Hi"; }

    private class DependentService(IGreeter greeter, int count = 5)
    {
        public IGreeter Greeter { get; } = greeter;
        public int Count { get; } = count;
    }

    private class ParamWiredService([Autowire(param: "app.name")] string appName)
    {
        public string AppName { get; } = appName;
    }

    private class EnvWiredService([Autowire(env: "ORCHESTRA_TEST_VAR")] string value)
    {
        public string Value { get; } = value;
    }

    private class CircularA(CircularB b) { public CircularB B { get; } = b; }
    private class CircularB(CircularA a) { public CircularA A { get; } = a; }

    private class NoPublicCtor { private NoPublicCtor() { } }

    [AsController]
    private class SampleController { }

    private class TagCollectorPass : ICompilerPass
    {
        public int TaggedCount { get; private set; }
        public void Process(ContainerBuilder builder)
            => TaggedCount = builder.FindTaggedServiceIds(ServiceTagNames.Controller).Count();
    }

    [Fact]
    public void Register_And_Get_Singleton_ReturnsSameInstance()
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

        var first = container.Get<IGreeter>();
        var second = container.Get<IGreeter>();

        Assert.NotSame(first, second);
    }

    [Fact]
    public void TryRegister_DoesNotOverwriteExistingRegistration()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, SimpleGreeter>();
        var result = container.TryRegister<IGreeter, AltGreeter>();
        container.Compile();

        Assert.Null(result);
        Assert.Equal("Hello", container.Get<IGreeter>().Greet());
    }

    [Fact]
    public void AutoWire_ResolvesDependenciesAndDefaultParameters()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, SimpleGreeter>();
        container.Register<DependentService>();
        container.Compile();

        var service = container.Get<DependentService>();

        Assert.Equal("Hello", service.Greeter.Greet());
        Assert.Equal(5, service.Count);
    }

    [Fact]
    public void AutoWire_ResolvesParametersAndEnvVariables()
    {
        Environment.SetEnvironmentVariable("ORCHESTRA_TEST_VAR", "from-env");
        try
        {
            var container = new ContainerBuilder();
            container.SetParameter("app.name", "Orchestra");
            container.SetParameter("app.secret", "%env(ORCHESTRA_TEST_VAR)%");
            container.Register<ParamWiredService>();
            container.Register<EnvWiredService>();
            container.Compile();

            Assert.Equal("Orchestra", container.Get<ParamWiredService>().AppName);
            Assert.Equal("from-env", container.Get<EnvWiredService>().Value);
            Assert.Equal("from-env", container.GetParameter("app.secret"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ORCHESTRA_TEST_VAR", null);
        }
    }

    [Fact]
    public void Decorate_WrapsExistingService()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, SimpleGreeter>();
        container.Decorate<IGreeter>((inner, _) => new DecoratedGreeter(inner));
        container.Compile();

        Assert.Equal("Hello!", container.Get<IGreeter>().Greet());
    }

    private class DecoratedGreeter(IGreeter inner) : IGreeter
    {
        public string Greet() => inner.Greet() + "!";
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
    public void ScanAssembly_And_CompilerPass_DiscoversTaggedServices()
    {
        var container = new ContainerBuilder();
        var pass = new TagCollectorPass();
        container.AddCompilerPass(pass);
        container.ScanAssembly(typeof(DependencyInjectionTests).Assembly, t => t == typeof(SampleController));
        container.Compile();

        Assert.True(container.Has(typeof(SampleController)));
        Assert.Equal(1, pass.TaggedCount);
    }

    [Fact]
    public void MissingService_ThrowsServiceNotFoundException()
    {
        var container = new ContainerBuilder();
        var ex = Assert.Throws<ServiceNotFoundException>(() => container.Get<IGreeter>());
        Assert.IsAssignableFrom<IDependencyInjectionException>(ex);
    }

    [Fact]
    public void CircularDependency_ThrowsServiceCircularReferenceException()
    {
        var container = new ContainerBuilder();
        container.Register<CircularA>();
        container.Register<CircularB>();

        var ex = Assert.Throws<ServiceCircularReferenceException>(() => container.Get<CircularA>());
        Assert.IsAssignableFrom<IDependencyInjectionException>(ex);
    }

    [Fact]
    public void MissingParameter_ThrowsParameterNotFoundException()
    {
        var container = new ContainerBuilder();
        var ex = Assert.Throws<ParameterNotFoundException>(() => container.GetParameter("missing.param"));
        Assert.IsAssignableFrom<IDependencyInjectionException>(ex);
    }

    [Fact]
    public void UnresolvableConstructor_ThrowsAutowireException()
    {
        var container = new ContainerBuilder();
        container.Register<NoPublicCtor>();

        var ex = Assert.Throws<AutowireException>(() => container.Get<NoPublicCtor>());
        Assert.IsAssignableFrom<IDependencyInjectionException>(ex);
    }
}
