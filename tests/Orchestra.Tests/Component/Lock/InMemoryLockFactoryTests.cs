using Orchestra.Component.Lock;

namespace Orchestra.Tests.Component.Lock;

public sealed class InMemoryLockFactoryTests
{
    [Fact]
    public async Task InMemoryLockFactory_PreventsConcurrentAcquisitionUntilReleased()
    {
        var factory = new InMemoryLockFactory();
        var lock1 = factory.CreateLock("job-1");
        var lock2 = factory.CreateLock("job-1");

        Assert.True(await lock1.AcquireAsync());
        Assert.False(await lock2.AcquireAsync());

        await lock1.ReleaseAsync();
        Assert.True(await lock2.AcquireAsync());
        await lock2.DisposeAsync();
    }
}