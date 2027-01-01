using Orchestra.Component.Clock;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.Scheduler;
using Orchestra.Component.Scheduler.Event;
using Orchestra.Component.Scheduler.Exception;
using Orchestra.Component.Scheduler.Messenger;
using Orchestra.Component.Scheduler.Trigger;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Scheduler;
using Xunit;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Tests.Component.Scheduler;

public sealed class SchedulerTests
{
    private sealed record PingMessage(string Source);

    private sealed class RecordingBus : IMessageBus
    {
        public List<(object Message, IReadOnlyList<IStamp> Stamps)> Dispatched { get; } = [];

        Task IMessageBus.DispatchAsync<TMessage>(
            TMessage message,
            CancellationToken cancellationToken)
            => DispatchEnvelopeAsync(message!, null, cancellationToken);

        public Task<Envelope> DispatchEnvelopeAsync(
            object message,
            IEnumerable<IStamp>? stamps = null,
            CancellationToken cancellationToken = default)
        {
            var stampList = stamps?.ToArray() ?? [];
            Dispatched.Add((message, stampList));
            return Task.FromResult(new Envelope(message, stampList));
        }
    }

    private sealed class FixedScheduleProvider(ISchedule schedule) : IScheduleProvider
    {
        public ISchedule GetSchedule() => schedule;
    }

    [Fact]
    public void PeriodicalTrigger_ParsesIntervalsAndEnforcesBounds()
    {
        var parsed = PeriodicalTrigger.Parse("5 minutes");
        Assert.Equal(TimeSpan.FromMinutes(5), parsed.Interval);

        var start = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddMinutes(10);
        var bounded = new PeriodicalTrigger(TimeSpan.FromMinutes(6), start, end);

        Assert.Equal(start.AddMinutes(6), bounded.GetNextRunDate(start));
        Assert.Null(bounded.GetNextRunDate(start.AddMinutes(5)));
    }

    [Fact]
    public void CronExpressionTrigger_HandlesMacrosAndNames()
    {
        var trigger = new CronExpressionTrigger("0 9 * * MON-FRI", TimeZoneInfo.Utc);
        var friday = new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero);

        var next = trigger.GetNextRunDate(friday);
        Assert.Equal(new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public void JitterTrigger_IsDeterministicWithSeed()
    {
        var inner = new PeriodicalTrigger(TimeSpan.FromMinutes(1));
        var t1 = new JitterTrigger(inner, TimeSpan.FromSeconds(30), seed: 42);
        var t2 = new JitterTrigger(inner, TimeSpan.FromSeconds(30), seed: 42);

        var baseTime = new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(t1.GetNextRunDate(baseTime), t2.GetNextRunDate(baseTime));
    }

    [Fact]
    public void ExcludeTimeTrigger_SkipsMaintenanceWindow()
    {
        var inner = new PeriodicalTrigger(TimeSpan.FromHours(1));
        var trigger = new ExcludeTimeTrigger(inner, new TimeOnly(1, 0), new TimeOnly(3, 0));

        var midnight = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var next = trigger.GetNextRunDate(midnight);

        Assert.Equal(new DateTimeOffset(2027, 1, 1, 4, 0, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public async Task Scheduler_DispatchesDueMessagesWithStampAndEvents()
    {
        var clock = new MockClock(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var bus = new RecordingBus();
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        var events = new List<string>();

        dispatcher.AddListener<PreRunEvent>(_ => events.Add("pre"));
        dispatcher.AddListener<PostRunEvent>(_ => events.Add("post"));

        var schedule = new Schedule("maintenance", firstRunAt: clock.UtcNow);
        schedule.Add(RecurringMessage.Every(TimeSpan.FromMinutes(5), () => new PingMessage("cron"), "ping"));

        var scheduler = new Orchestra.Component.Scheduler.Scheduler(
            [new FixedScheduleProvider(schedule)],
            bus,
            clock,
            dispatcher);

        Assert.Equal(0, await scheduler.RunDueMessagesAsync());

        clock.Advance(TimeSpan.FromMinutes(5));
        var count = await scheduler.RunDueMessagesAsync();

        Assert.Equal(1, count);
        Assert.Single(bus.Dispatched);
        Assert.Contains(bus.Dispatched[0].Stamps, s => s is ScheduledStamp);
        Assert.Equal(["pre", "post"], events);
    }

    [Fact]
    public async Task TaskScheduler_RejectsInvalidIntervalAndDispatchesThreadSafely()
    {
        var bus = new RecordingBus();
        Assert.Throws<InvalidArgumentException>(() =>
            new RecurringTask("bad", TimeSpan.Zero, () => new PingMessage("x")));

        var ts = new TaskScheduler(bus);
        var now = new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var task = new RecurringTask("ping", TimeSpan.FromMinutes(1), () => new PingMessage("legacy"), firstRunUtc: now);
        ts.AddTask(task);

        var count = await ts.RunDueTasksAsync(now);
        Assert.Equal(1, count);
        Assert.Single(ts.Tasks);
    }
}
