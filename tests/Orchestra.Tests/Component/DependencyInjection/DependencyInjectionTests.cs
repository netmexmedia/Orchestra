using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Component.DependencyInjection.ParameterBag;
using Orchestra.Contracts.Service;
using Xunit;

namespace Orchestra.Tests.Component.DependencyInjection;

public class DependencyInjectionTests
{
    private interface IClockStub;
    private sealed class SystemClockStub : IClockStub;
    private sealed class FixedClockStub : IClockStub;

    private interface IGreeter
    {
        string Greet(string name);
    }

    private sealed class PlainGreeter : IGreeter
    {
        public string Greet(string name) => $"Hello, {name}";
    }

    [AsDecorator(typeof(IGreeter), priority: 10)]
    private sealed class UppercaseGreeterDecorator(IGreeter inner) : IGreeter
    {
        public string Greet(string name) => inner.Greet(name).ToUpperInvariant();
    }

    [AsDecorator(typeof(IGreeter), priority: 20)]
    private sealed class ExclamationGreeterDecorator(IGreeter inner) : IGreeter
    {
        public string Greet(string name) => $"{inner.Greet(name)}!";
    }

    private interface IAliasMarker;

    [AsAlias(typeof(IAliasMarker))]
    private sealed class AliasedService : IAliasMarker;

    private sealed class ScopedUnitOfWork : IDisposable
    {
        public Guid Id { get; } = Guid.NewGuid();
        public bool IsDisposed { get; private set; }
        public void Dispose() => IsDisposed = true;
    }

    private sealed class SingletonConsumerOfScoped(ScopedUnitOfWork uow)
    {
        public ScopedUnitOfWork UnitOfWork { get; } = uow;
    }

    private sealed class SingletonTargetingScoped([Target("uow")] ScopedUnitOfWork uow)
    {
        public ScopedUnitOfWork UnitOfWork { get; } = uow;
    }

    private sealed class CycleA(CycleB b)
    {
        public CycleB B { get; } = b;
    }

    private sealed class CycleB(CycleA a)
    {
        public CycleA A { get; } = a;
    }

    private interface IHandler
    {
        string Name { get; }
    }

    private sealed class AlphaHandler : IHandler
    {
        public string Name => "alpha";
        public static string GetDefaultIndex() => "alpha_key";
        public static int GetDefaultPriority() => 5;
    }

    private sealed class BetaHandler : IHandler
    {
        public string Name => "beta";
        public static string GetDefaultIndex() => "beta_key";
        public static int GetDefaultPriority() => 20;
    }

    private sealed class HandlerConsumer(
        [TaggedIterator("app.handler", defaultIndexMethod: "GetDefaultIndex", defaultPriorityMethod: "GetDefaultPriority")]
        IReadOnlyDictionary<string, IHandler> keyedHandlers,
        [TaggedIterator("app.handler", defaultPriorityMethod: "GetDefaultPriority")]
        IEnumerable<IHandler> orderedHandlers,
        [AutowireLocator("app.handler", defaultIndexMethod: "GetDefaultIndex")]
        IServiceLocator<IHandler> locator)
    {
        public IReadOnlyDictionary<string, IHandler> KeyedHandlers { get; } = keyedHandlers;
        public IEnumerable<IHandler> OrderedHandlers { get; } = orderedHandlers;
        public IServiceLocator<IHandler> Locator { get; } = locator;
    }

    private sealed class SubscriberConsumer(IServiceLocator<object> locator) : IServiceSubscriber
    {
        public IServiceLocator<object> Locator { get; } = locator;

        public static IReadOnlyList<SubscribedService> GetSubscribedServices() =>
        [
            new("clock", typeof(IClockStub)),
            new("optional", typeof(IGreeter), Nullable: true)
        ];
    }

    private sealed class ParameterizedService(
        [Autowire(param: "%app.endpoint%")] Uri endpoint,
        [Autowire(param: "%app.timeout%")] TimeSpan timeout,
        [Autowire(param: "%app.launch_date%")] DateOnly launchDate,
        [Autowire(env: "ORCHESTRA_TEST_MISSING_ENV")] string fallback = "default-env")
    {
        public Uri Endpoint { get; } = endpoint;
        public TimeSpan Timeout { get; } = timeout;
        public DateOnly LaunchDate { get; } = launchDate;
        public string Fallback { get; } = fallback;
    }

    private sealed class StatefulCacheService : IResettable
    {
        public int ResetCount { get; private set; }
        public void Reset() => ResetCount++;
    }

    private sealed class DisposableResource : IDisposable
    {
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    [Fact]
    public void Lifetimes_And_Scopes_ManageInstancesAndDisposal()
    {
        var builder = new ContainerBuilder();
        builder.Register<SystemClockStub>(ServiceLifetime.Singleton);
        builder.Register<ScopedUnitOfWork>(ServiceLifetime.Scoped);
        builder.Register<PlainGreeter>(ServiceLifetime.Transient);
        builder.Compile();

        var s1 = builder.Get<SystemClockStub>();
        var s2 = builder.Get<SystemClockStub>();
        Assert.Same(s1, s2);

        var t1 = builder.Get<PlainGreeter>();
        var t2 = builder.Get<PlainGreeter>();
        Assert.NotSame(t1, t2);

        Assert.Throws<CaptiveDependencyException>(() => builder.Get<ScopedUnitOfWork>());

        ScopedUnitOfWork scopedInstance;
        using (var scope = builder.CreateScope())
        {
            var u1 = scope.ServiceProvider.Get<ScopedUnitOfWork>();
            var u2 = scope.ServiceProvider.Get<ScopedUnitOfWork>();
            Assert.Same(u1, u2);
            Assert.False(u1.IsDisposed);
            scopedInstance = u1;
        }

        Assert.True(scopedInstance.IsDisposed);
    }

    [Fact]
    public void Compile_DetectsCaptiveDependencies_DirectAndViaTarget()
    {
        var directBuilder = new ContainerBuilder();
        directBuilder.Register<ScopedUnitOfWork>(ServiceLifetime.Scoped);
        directBuilder.Register<SingletonConsumerOfScoped>(ServiceLifetime.Singleton);

        var directEx = Assert.Throws<CaptiveDependencyException>(() => directBuilder.Compile());
        Assert.Equal(typeof(SingletonConsumerOfScoped), directEx.ConsumerType);
        Assert.Equal(typeof(ScopedUnitOfWork), directEx.ScopedServiceType);

        var targetedBuilder = new ContainerBuilder();
        targetedBuilder.Register<ScopedUnitOfWork>(ServiceLifetime.Scoped).Name = "uow";
        targetedBuilder.Register<SingletonTargetingScoped>(ServiceLifetime.Singleton);

        Assert.Throws<CaptiveDependencyException>(() => targetedBuilder.Compile());
    }

    [Fact]
    public void Compile_DetectsCircularDependencies()
    {
        var builder = new ContainerBuilder();
        builder.Register<CycleA>();
        builder.Register<CycleB>();

        var ex = Assert.Throws<ServiceCircularReferenceException>(() => builder.Compile());
        Assert.Contains(typeof(CycleA), ex.Path);
        Assert.Contains(typeof(CycleB), ex.Path);
    }

    [Fact]
    public void ParameterBag_ResolvesNestedPlaceholders_ConvertsTypes_AndDetectsCycles()
    {
        var builder = new ContainerBuilder();
        builder.SetParameter("app.host", "api.orchestra.local");
        builder.SetParameter("app.port", 8443);
        builder.SetParameter("app.endpoint", "https://%app.host%:%app.port%/v1");
        builder.SetParameter("app.timeout", "00:00:30");
        builder.SetParameter("app.launch_date", "2027-01-02");
        builder.Register<ParameterizedService>();
        builder.Compile();

        var service = builder.Get<ParameterizedService>();
        Assert.Equal(new Uri("https://api.orchestra.local:8443/v1"), service.Endpoint);
        Assert.Equal(TimeSpan.FromSeconds(30), service.Timeout);
        Assert.Equal(new DateOnly(2027, 1, 2), service.LaunchDate);
        Assert.Equal("default-env", service.Fallback);

        Assert.Throws<InvalidOperationException>(() => builder.SetParameter("after.compile", "x"));

        var cyclicBag = new ParameterBag();
        cyclicBag.Set("a", "%b%");
        cyclicBag.Set("b", "%a%");
        Assert.Throws<ParameterCircularReferenceException>(() => cyclicBag.Get("a"));
    }

    [Fact]
    public void Decorators_And_Aliases_WrapInPriorityOrder()
    {
        var builder = new ContainerBuilder();
        builder.Register<IGreeter, PlainGreeter>();
        builder.Register<UppercaseGreeterDecorator>();
        builder.Register<ExclamationGreeterDecorator>();
        builder.Register<AliasedService>();
        builder.Compile();

        var greeter = builder.Get<IGreeter>();
        Assert.Equal("HELLO, WORLD!", greeter.Greet("world"));

        var aliased = builder.Get<IAliasMarker>();
        Assert.IsType<AliasedService>(aliased);
    }

    [Fact]
    public void TaggedIterator_AutowireLocator_And_ServiceSubscriber_ResolveCorrectly()
    {
        var builder = new ContainerBuilder();
        builder.Register<AlphaHandler>().AddTag("app.handler");
        builder.Register<BetaHandler>().AddTag("app.handler");
        builder.Register<HandlerConsumer>();
        builder.Register<IClockStub, FixedClockStub>();
        builder.Register<SubscriberConsumer>();
        builder.Compile();

        var consumer = builder.Get<HandlerConsumer>();
        Assert.Equal(["beta", "alpha"], consumer.OrderedHandlers.Select(h => h.Name).ToArray());
        Assert.Equal("alpha", consumer.KeyedHandlers["alpha_key"].Name);
        Assert.Equal("beta", consumer.KeyedHandlers["beta_key"].Name);
        Assert.True(consumer.Locator.Has("alpha_key"));
        Assert.Equal("beta", consumer.Locator.Get("beta_key").Name);

        var subscriber = builder.Get<SubscriberConsumer>();
        Assert.IsType<FixedClockStub>(subscriber.Locator.Get("clock"));
        Assert.False(subscriber.Locator.Has("optional"));
        Assert.Null(subscriber.Locator.Get("optional"));
    }

    [Fact]
    public void ServicesResetter_And_ContainerDisposal_CleanUpState()
    {
        var preRegistered = new DisposableResource();
        var builder = new ContainerBuilder();
        builder.Register<StatefulCacheService>();
        builder.RegisterInstance(preRegistered);
        builder.Compile();

        var stateful = builder.Get<StatefulCacheService>();
        var resetter = builder.Get<IResettable>();
        resetter.Reset();

        Assert.Equal(1, stateful.ResetCount);

        builder.Dispose();
        Assert.True(preRegistered.Disposed);
    }
}
