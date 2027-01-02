using Orchestra.Component.Scheduler.Exception;
using Orchestra.Component.Scheduler.Trigger;
using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler;

public sealed class RecurringMessage : IRecurringMessage
{
    private readonly Func<MessageContext, object> _factory;

    private RecurringMessage(string id, ITrigger trigger, Func<MessageContext, object> factory)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new InvalidArgumentException("Recurring message id cannot be empty.");
        }

        Id = id;
        Trigger = trigger ?? throw new ArgumentNullException(nameof(trigger));
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public string Id { get; }

    public ITrigger Trigger { get; }

    public object CreateMessage(MessageContext context) => _factory(context);

    public static RecurringMessage Every(TimeSpan interval, Func<object> messageFactory, string? id = null)
        => Every(interval, _ => messageFactory(), id);

    public static RecurringMessage Every(TimeSpan interval, Func<MessageContext, object> messageFactory, string? id = null)
        => new(id ?? $"every_{interval.TotalSeconds:0.##}s_{Guid.NewGuid():N}", new PeriodicalTrigger(interval), messageFactory);

    public static RecurringMessage Cron(string expression, Func<object> messageFactory, string? id = null, TimeZoneInfo? timeZone = null)
        => Cron(expression, _ => messageFactory(), id, timeZone);

    public static RecurringMessage Cron(string expression, Func<MessageContext, object> messageFactory, string? id = null, TimeZoneInfo? timeZone = null)
        => new(id ?? $"cron_{Guid.NewGuid():N}", new CronExpressionTrigger(expression, timeZone), messageFactory);

    public static RecurringMessage TriggeredBy(ITrigger trigger, Func<MessageContext, object> messageFactory, string? id = null)
        => new(id ?? $"trigger_{Guid.NewGuid():N}", trigger, messageFactory);

    public RecurringMessage WithJitter(TimeSpan maxJitter, int? seed = null)
        => new(Id, new JitterTrigger(Trigger, maxJitter, seed), _factory);

    public RecurringMessage Except(TimeOnly startExcluded, TimeOnly endExcluded, TimeZoneInfo? timeZone = null)
        => new(Id, new ExcludeTimeTrigger(Trigger, startExcluded, endExcluded, timeZone), _factory);
}
