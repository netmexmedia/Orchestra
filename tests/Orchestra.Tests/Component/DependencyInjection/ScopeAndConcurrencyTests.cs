using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Exception;
using Xunit;

namespace Orchestra.Tests.Component.DependencyInjection;

public sealed class ScopeAndConcurrencyTests
{
    public sealed class TrackedDisposable(string id, List<string> log) : IDisposable
    {
        public bool IsDisposed { get; private set; }
        public void Dispose()
        {
            IsDisposed = true;
            log.Add(id);
        }
    }

    public sealed class TrackedAsyncDisposable(string id, List<string> log) : IAsyncDisposable
    {
        public bool IsDisposed { get; private set; }
        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            log.Add(id);
            return ValueTask.CompletedTask;
        }
    }

    public sealed class ScopedContext
    {
        public Guid Id { get; } = Guid.NewGuid();
    }

    public sealed class SingletonCapturingScoped(ScopedContext context)
    {
        public ScopedContext Context { get; } = context;
    }

    public sealed class SlowSingleton
    {
        private static int _constructions;
        public static int Constructions => _constructions;

        public SlowSingleton()
        {
            Interlocked.Increment(ref _constructions);
            Thread.Sleep(25);
        }

        public static void ResetCounter() => Interlocked.Exchange(ref _constructions, 0);
    }

    [Fact]
    public void ScopedService_IsSharedWithinScope_AndIsolatedAcrossScopes()
    {
        var container = new ContainerBuilder();
        container.Register<ScopedContext>(ServiceLifetime.Scoped);
        container.Compile();

        using var scope1 = container.CreateScope();
        using var scope2 = container.CreateScope();

        Assert.Same(scope1.ServiceProvider.Get<ScopedContext>(), scope1.ServiceProvider.Get<ScopedContext>());
        Assert.NotSame(scope1.ServiceProvider.Get<ScopedContext>(), scope2.ServiceProvider.Get<ScopedContext>());
    }

    [Fact]
    public async Task Scope_DisposesScopedServicesInReverseOrder_AndPreventsPostDisposeAccess()
    {
        var log = new List<string>();
        var container = new ContainerBuilder();
        container.Register(_ => new TrackedDisposable("first", log), ServiceLifetime.Scoped);
        container.Register(_ => new TrackedAsyncDisposable("second", log), ServiceLifetime.Scoped);
        container.Compile();

        var scope = container.CreateScope();
        var syncSvc = scope.ServiceProvider.Get<TrackedDisposable>();
        var asyncSvc = scope.ServiceProvider.Get<TrackedAsyncDisposable>();

        await scope.DisposeAsync();

        Assert.True(syncSvc.IsDisposed);
        Assert.True(asyncSvc.IsDisposed);
        Assert.Equal(["second", "first"], log);
        Assert.Throws<ObjectDisposedException>(() => scope.ServiceProvider.Get<TrackedDisposable>());
    }

    [Fact]
    public void RootContainer_DisposesSingletons_OnDispose()
    {
        var log = new List<string>();
        var container = new ContainerBuilder();
        container.Register(_ => new TrackedDisposable("singleton", log), ServiceLifetime.Singleton);
        container.Compile();

        var singleton = container.Get<TrackedDisposable>();
        container.Dispose();

        Assert.True(singleton.IsDisposed);
        Assert.Equal(["singleton"], log);
        Assert.Throws<ObjectDisposedException>(() => container.Get<TrackedDisposable>());
    }

    [Fact]
    public void CaptiveDependency_ThrowsAtCompileTime_AndOnDirectRootResolution()
    {
        var container = new ContainerBuilder();
        container.Register<ScopedContext>(ServiceLifetime.Scoped);
        container.Register<SingletonCapturingScoped>(ServiceLifetime.Singleton);

        var ex = Assert.Throws<CaptiveDependencyException>(() => container.Compile());
        Assert.IsAssignableFrom<IDependencyInjectionException>(ex);

        var rootOnly = new ContainerBuilder();
        rootOnly.Register<ScopedContext>(ServiceLifetime.Scoped);
        rootOnly.Compile();

        Assert.Throws<CaptiveDependencyException>(() => rootOnly.Get<ScopedContext>());
    }

    [Fact]
    public async Task ConcurrentResolution_IsThreadSafe_AndConstructsSingletonOnce()
    {
        SlowSingleton.ResetCounter();
        var container = new ContainerBuilder();
        container.Register<SlowSingleton>(ServiceLifetime.Singleton);
        container.Compile();

        var results = await Task.WhenAll(
            Enumerable.Range(0, 16).Select(_ => Task.Run(() => container.Get<SlowSingleton>())));

        Assert.Equal(1, SlowSingleton.Constructions);
        Assert.All(results, item => Assert.Same(results[0], item));
    }
}
