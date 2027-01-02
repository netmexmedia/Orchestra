namespace Orchestra.Component.DependencyInjection.Scope;

internal sealed class ServiceScope(ContainerBuilder root) : IServiceScope, IOrchestraContainer
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, object> _scopedInstances = new();
    private readonly List<object> _disposables = [];
    private int _disposed;

    public IOrchestraContainer ServiceProvider => this;

    public bool Has(Type serviceType)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        return serviceType == typeof(IServiceScope)
               || serviceType == typeof(IOrchestraContainer)
               || root.Has(serviceType);
    }

    public T Get<T>() where T : notnull => (T)Get(typeof(T));

    public object Get(Type serviceType)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

        if (serviceType == typeof(IServiceScope) || serviceType == typeof(IOrchestraContainer))
            return this;

        return root.ResolveFromScopeContainer(serviceType, this);
    }

    internal object GetOrAddScoped(Type serviceType, Func<object> factory)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed != 0, this);

            if (_scopedInstances.TryGetValue(serviceType, out var existing))
                return existing;

            var instance = factory();
            _scopedInstances[serviceType] = instance;
            TrackDisposable(instance);
            return instance;
        }
    }

    internal void TrackDisposable(object instance)
    {
        if (instance is IDisposable or IAsyncDisposable
            && !ReferenceEquals(instance, this)
            && !ReferenceEquals(instance, root))
        {
            lock (_lock)
            {
                if (_disposed == 0)
                {
                    _disposables.Add(instance);
                }
            }
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        List<object> toDispose;
        lock (_lock)
        {
            toDispose = [.. _disposables];
            _disposables.Clear();
            _scopedInstances.Clear();
        }

        for (var i = toDispose.Count - 1; i >= 0; i--)
        {
            switch (toDispose[i])
            {
                case IDisposable disposable:
                    disposable.Dispose();
                    break;
                case IAsyncDisposable asyncDisposable:
                    asyncDisposable.DisposeAsync().AsTask().GetAwaiter().GetResult();
                    break;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        List<object> toDispose;
        lock (_lock)
        {
            toDispose = [.. _disposables];
            _disposables.Clear();
            _scopedInstances.Clear();
        }

        for (var i = toDispose.Count - 1; i >= 0; i--)
        {
            switch (toDispose[i])
            {
                case IAsyncDisposable asyncDisposable:
                    await asyncDisposable.DisposeAsync().ConfigureAwait(false);
                    break;
                case IDisposable disposable:
                    disposable.Dispose();
                    break;
            }
        }
    }
}
