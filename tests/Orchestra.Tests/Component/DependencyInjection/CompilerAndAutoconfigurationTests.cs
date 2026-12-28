using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Contracts.Service;
using Xunit;

namespace Orchestra.Tests.Component.DependencyInjection;

public sealed class CompilerAndAutoconfigurationTests
{
    public interface IClock { string Now(); }

    [AsAlias(typeof(IClock))]
    public sealed class SystemClock : IClock
    {
        public string Now() => "2026-12-28";
    }

    [AsDecorator(typeof(IClock), priority: 10)]
    public sealed class BracketedClockDecorator(IClock inner) : IClock
    {
        public string Now() => $"[{inner.Now()}]";
    }

    [Autoconfigure(tags: ["custom.tag"], shared: false)]
    public sealed class PrototypeTaggedService;

    [AsController]
    public sealed class SampleController;

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DomainModuleAttribute(string name) : Attribute
    {
        public string Name { get; } = name;
    }

    [DomainModule("billing")]
    public sealed class BillingModule;

    public interface IPlugin { }
    public sealed class AlphaPlugin : IPlugin { }
    public sealed class BetaPlugin : IPlugin { }

    private sealed class CircularA(CircularB b) { public CircularB B { get; } = b; }
    private sealed class CircularB(CircularA a) { public CircularA A { get; } = a; }

    private sealed class RecordingPass(string name, List<string> log) : ICompilerPass
    {
        public void Process(ContainerBuilder builder) => log.Add(name);
    }

    [Fact]
    public void CompilerPasses_ExecuteInPhaseAndPriorityOrder()
    {
        var log = new List<string>();
        var container = new ContainerBuilder();

        container.AddCompilerPass(new RecordingPass("after", log), PassConfigType.AfterRemoving);
        container.AddCompilerPass(new RecordingPass("opt-low", log), PassConfigType.Optimization, priority: 1);
        container.AddCompilerPass(new RecordingPass("opt-high", log), PassConfigType.Optimization, priority: 10);
        container.AddCompilerPass(new RecordingPass("before", log), PassConfigType.BeforeOptimization);

        container.Compile();

        Assert.Equal(["before", "opt-high", "opt-low", "after"], log);
    }

    [Fact]
    public void InterfaceAndAttributeAutoconfiguration_ApplyTagsAndLifetimes()
    {
        var container = new ContainerBuilder();
        container.RegisterForAutoconfiguration<IPlugin>().AddTag("app.plugin");
        container.RegisterAttributeForAutoconfiguration<DomainModuleAttribute>((def, attr) =>
            def.AddTag("app.domain", new Dictionary<string, object?> { ["name"] = attr.Name }));

        container.ScanAssembly(
            typeof(CompilerAndAutoconfigurationTests).Assembly,
            t => t is { IsNestedPublic: true } && t.DeclaringType == typeof(CompilerAndAutoconfigurationTests));
        container.Compile();

        Assert.Equal(2, container.FindTaggedServiceIds("app.plugin").Count());
        Assert.Single(container.FindTaggedServiceIds(ServiceTagNames.Controller));

        var domainTag = container.FindTaggedServiceIds("app.domain").Single().Tag;
        Assert.Equal("billing", domainTag.GetAttribute("name", ""));

        Assert.Equal("[2026-12-28]", container.Get<IClock>().Now());
        Assert.NotSame(container.Get<PrototypeTaggedService>(), container.Get<PrototypeTaggedService>());
    }

    [Fact]
    public void CircularDependency_ThrowsAtCompileTime_WithFullCyclePath()
    {
        var container = new ContainerBuilder();
        container.Register<CircularA>();
        container.Register<CircularB>();

        var ex = Assert.Throws<ServiceCircularReferenceException>(() => container.Compile());
        Assert.IsAssignableFrom<IDependencyInjectionException>(ex);
        Assert.Contains("CircularA -> CircularB -> CircularA", ex.Message);
    }
}
