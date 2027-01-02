using Orchestra.Component.Lock;
using Orchestra.Component.Lock.Store;
using Orchestra.Component.Lock.Strategy;
using Orchestra.Contracts.Lock;
using Orchestra.Contracts.Lock.Exception;
using Xunit;

namespace Orchestra.Tests.Component.Lock;

public sealed class LockTests : IDisposable
{
    private sealed class ManualTimeProvider(DateTimeOffset startUtc) : TimeProvider
    {
        private DateTimeOffset _utcNow = startUtc;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }

    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"orchestra-lock-tests-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task InMemoryLock_AcquiresBlocksConflictAndReleasesCleanly()
    {
        var factory = new InMemoryLockFactory();
        await using var lockA = factory.CreateLock("order:42");
        await using var lockB = factory.CreateLock("order:42");

        Assert.False(lockA.IsAcquired);
        Assert.True(await lockA.AcquireAsync());
        Assert.True(lockA.IsAcquired);
        Assert.NotNull(lockA.RemainingLifetime);

        // Second owner cannot acquire while held
        Assert.False(await lockB.AcquireAsync());
        Assert.False(lockB.IsAcquired);

        // Release frees resource for second owner
        await lockA.ReleaseAsync();
        Assert.False(lockA.IsAcquired);
        Assert.Null(lockA.RemainingLifetime);

        Assert.True(await lockB.AcquireAsync());
        Assert.True(lockB.IsAcquired);
    }

    [Fact]
    public async Task Lock_ReAcquiringOwnedLock_RefreshesLifetimeInsteadOfConflicting()
    {
        var timeProvider = new ManualTimeProvider(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var factory = new InMemoryLockFactory(timeProvider);
        await using var @lock = factory.CreateLock("job:sync", TimeSpan.FromSeconds(10));

        Assert.True(await @lock.AcquireAsync());
        timeProvider.Advance(TimeSpan.FromSeconds(7));
        Assert.Equal(TimeSpan.FromSeconds(3), @lock.RemainingLifetime);

        // Re-acquiring on the same instance extends TTL back to 10s
        Assert.True(await @lock.AcquireAsync());
        Assert.Equal(TimeSpan.FromSeconds(10), @lock.RemainingLifetime);
    }

    [Fact]
    public async Task Lock_ExpiresAfterTtl_AndAllowsTakeover()
    {
        var timeProvider = new ManualTimeProvider(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var factory = new InMemoryLockFactory(timeProvider);

        await using var lockA = factory.CreateLock("invoice:99", TimeSpan.FromSeconds(15));
        await using var lockB = factory.CreateLock("invoice:99", TimeSpan.FromSeconds(15));

        Assert.True(await lockA.AcquireAsync());
        Assert.False(await lockB.AcquireAsync());

        timeProvider.Advance(TimeSpan.FromSeconds(16));

        Assert.False(lockA.IsAcquired);
        await Assert.ThrowsAsync<LockExpiredException>(() => lockA.RefreshAsync());

        Assert.True(await lockB.AcquireAsync());
        Assert.True(lockB.IsAcquired);
    }

    [Fact]
    public async Task Lock_RefreshAsync_ExtendsExpirationAndPreventsTimeout()
    {
        var timeProvider = new ManualTimeProvider(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var factory = new InMemoryLockFactory(timeProvider);

        await using var lockA = factory.CreateLock("report:annual", TimeSpan.FromSeconds(10));
        await using var lockB = factory.CreateLock("report:annual", TimeSpan.FromSeconds(10));

        Assert.True(await lockA.AcquireAsync());
        timeProvider.Advance(TimeSpan.FromSeconds(8));

        await lockA.RefreshAsync(TimeSpan.FromSeconds(20));
        timeProvider.Advance(TimeSpan.FromSeconds(12));

        Assert.True(lockA.IsAcquired);
        Assert.False(await lockB.AcquireAsync());
    }

    [Fact]
    public async Task Lock_AutoReleaseFalse_RetainsLockAcrossDispose()
    {
        var store = new InMemoryStore();
        var factory = new LockFactory(store);

        var handoffLock = factory.CreateLock("workflow:step-1", TimeSpan.FromMinutes(5), autoRelease: false);
        Assert.True(await handoffLock.AcquireAsync());
        await handoffLock.DisposeAsync();

        // Still locked for another contender after disposal
        await using var contender = factory.CreateLock("workflow:step-1");
        Assert.False(await contender.AcquireAsync());
    }

    [Fact]
    public async Task Lock_BlockingAcquire_WaitsUntilReleased()
    {
        var store = new SemaphoreStore();
        var factory = new LockFactory(store);

        var lockA = factory.CreateLock("critical-section");
        var lockB = factory.CreateLock("critical-section");

        Assert.True(await lockA.AcquireAsync());

        var acquireBTask = lockB.AcquireAsync(blocking: true);
        await Task.Delay(30);
        Assert.False(acquireBTask.IsCompleted);

        await lockA.ReleaseAsync();
        Assert.True(await acquireBTask);
        Assert.True(lockB.IsAcquired);

        await lockB.DisposeAsync();
        await lockA.DisposeAsync();
    }

    [Fact]
    public async Task FileStore_EnforcesMutualExclusionAndCleansUpLockFile()
    {
        var store = new FileStore(_tempDir, TimeSpan.FromMilliseconds(10));
        var factory = new LockFactory(store);

        await using var lockA = factory.CreateLock("disk-resource/alpha");
        await using var lockB = factory.CreateLock("disk-resource/alpha");

        Assert.True(await lockA.AcquireAsync());
        Assert.False(await lockB.AcquireAsync());

        await lockA.ReleaseAsync();
        Assert.Empty(Directory.GetFiles(_tempDir));

        Assert.True(await lockB.AcquireAsync());
        Assert.True(lockB.IsAcquired);
    }

    [Fact]
    public async Task CombinedStore_ConsensusAndUnanimousStrategies_CoordinateAndRollback()
    {
        var store1 = new InMemoryStore();
        var store2 = new InMemoryStore();
        var store3 = new InMemoryStore();

        // Pre-occupy store2 and store3 so consensus (2/3) cannot be reached
        var blockerKey2 = new Key("cluster:node");
        var blockerKey3 = new Key("cluster:node");
        await store2.SaveAsync(blockerKey2);
        await store3.SaveAsync(blockerKey3);

        var consensus = new CombinedStore([store1, store2, store3], new ConsensusStrategy());
        var attemptKey = new Key("cluster:node");

        await Assert.ThrowsAsync<LockConflictedException>(() => consensus.SaveAsync(attemptKey));

        // Verify store1 was rolled back cleanly when quorum failed
        Assert.False(await store1.ExistsAsync(attemptKey));

        // Free store2 -> now 2 of 3 stores succeed (quorum met!)
        await store2.DeleteAsync(blockerKey2);
        await consensus.SaveAsync(attemptKey);
        Assert.True(await consensus.ExistsAsync(attemptKey));

        // Unanimous strategy still fails because store3 is held
        var unanimous = new CombinedStore([store1, store2, store3], new UnanimousStrategy());
        await Assert.ThrowsAsync<LockConflictedException>(() => unanimous.SaveAsync(new Key("cluster:node")));
    }

    [Fact]
    public async Task TraceableStore_RecordsOperationsAndErrors()
    {
        var inner = new InMemoryStore();
        var traceable = new TraceableStore(inner);
        var factory = new LockFactory(traceable);

        await using var lockA = factory.CreateLock("traced:item");
        await using var lockB = factory.CreateLock("traced:item");

        Assert.True(await lockA.AcquireAsync());
        Assert.False(await lockB.AcquireAsync());
        await lockA.ReleaseAsync();

        var traces = traceable.Traces;
        Assert.Contains(traces, t => t.Operation == "Save" && t.Succeeded);
        Assert.Contains(traces, t => t.Operation == "Save" && !t.Succeeded && t.ErrorMessage is not null);
        Assert.Contains(traces, t => t.Operation == "Delete" && t.Succeeded);
    }

    [Fact]
    public async Task NullStore_AlwaysAllowsAcquisitionWithoutContention()
    {
        var factory = new LockFactory(new NullStore());

        await using var lockA = factory.CreateLock("noop");
        await using var lockB = factory.CreateLock("noop");

        Assert.True(await lockA.AcquireAsync());
        Assert.True(await lockB.AcquireAsync());
    }

    [Fact]
    public async Task InMemoryStore_PruneRemovesExpiredEntries()
    {
        var timeProvider = new ManualTimeProvider(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var store = new InMemoryStore(timeProvider);

        var key1 = new Key("k1", timeProvider);
        key1.ResetLifetime(TimeSpan.FromSeconds(5));
        await store.SaveAsync(key1);

        var key2 = new Key("k2", timeProvider);
        key2.ResetLifetime(TimeSpan.FromSeconds(30));
        await store.SaveAsync(key2);

        timeProvider.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(1, store.Prune());
        Assert.False(await store.ExistsAsync(key1));
        Assert.True(await store.ExistsAsync(key2));
    }

    [Fact]
    public void InvalidArguments_ThrowExpectedExceptions()
    {
        var factory = new InMemoryLockFactory();

        Assert.Throws<ArgumentException>(() => factory.CreateLock("   "));
        Assert.Throws<InvalidTtlException>(() => factory.CreateLock("res", TimeSpan.Zero));
        Assert.Throws<InvalidTtlException>(() => factory.CreateLock("res", TimeSpan.FromSeconds(-5)));
    }
}
