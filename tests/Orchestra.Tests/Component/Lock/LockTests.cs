using Orchestra.Component.Lock;
using Orchestra.Component.Lock.Exception;
using Xunit;

namespace Orchestra.Tests.Component.Lock;

public class LockTests
{
    private sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Current { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Current;
    }

    [Fact]
    public async Task AcquireAsync_PreventsContention_And_ReleasesOnDispose()
    {
        var factory = new InMemoryLockFactory();
        var lock1 = factory.CreateLock("invoice:42", TimeSpan.FromSeconds(30));
        var lock2 = factory.CreateLock("invoice:42", TimeSpan.FromSeconds(30));

        Assert.True(await lock1.AcquireAsync());
        Assert.True(lock1.IsAcquired);
        Assert.False(await lock2.AcquireAsync());

        await lock1.DisposeAsync();
        Assert.False(lock1.IsAcquired);

        Assert.True(await lock2.AcquireAsync());
        await lock2.DisposeAsync();
    }

    [Fact]
    public async Task ExpiredLock_CanBeReacquired_WithoutStaleOwnerReleasingNewLock()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
        var factory = new InMemoryLockFactory(clock);

        var lock1 = factory.CreateLock("job:sync", TimeSpan.FromSeconds(10));
        var lock2 = factory.CreateLock("job:sync", TimeSpan.FromSeconds(30));
        var lock3 = factory.CreateLock("job:sync", TimeSpan.FromSeconds(30));

        Assert.True(await lock1.AcquireAsync());

        // Advance past lock1 TTL
        clock.Current = clock.Current.AddSeconds(11);
        Assert.False(lock1.IsAcquired);

        // lock2 acquires expired resource
        Assert.True(await lock2.AcquireAsync());

        // Late release from lock1 must NOT delete lock2's active lock
        await lock1.ReleaseAsync();
        Assert.False(await lock3.AcquireAsync());

        await lock2.DisposeAsync();
        Assert.True(await lock3.AcquireAsync());
        await lock3.DisposeAsync();

        var ex = new LockConflictedException("job:sync");
        Assert.IsAssignableFrom<ILockException>(ex);
    }
}
