using Orchestra.Component.Clock;
using Orchestra.Component.Scheduler.Event;
using Orchestra.Component.Scheduler.Exception;
using Orchestra.Component.Scheduler.Messenger;
using Orchestra.Contracts.Clock;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler;

public sealed class Scheduler : IScheduler
{
    private readonly Dictionary<string, IScheduleProvider> _providers;
    private readonly IMessageBus _bus;
    private readonly MessageGenerator _generator;
    private readonly IEventDispatcher? _dispatcher;

    public Scheduler(
        IEnumerable<IScheduleProvider> providers,
        IMessageBus bus,
        IClock? clock = null,
        IEventDispatcher? dispatcher = null)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        _dispatcher = dispatcher;
        _generator = new MessageGenerator(clock ?? new SystemClock());

        _providers = new Dictionary<string, IScheduleProvider>(StringComparer.Ordinal);
        foreach (var provider in providers)
        {
            ArgumentNullException.ThrowIfNull(provider);
            var schedule = provider.GetSchedule();
            _providers[schedule.Name] = provider;
        }
    }

    public IReadOnlyList<string> ScheduleNames => _providers.Keys.ToArray();

    public async ValueTask<int> RunDueMessagesAsync(string? scheduleName = null, CancellationToken cancellationToken = default)
    {
        var targets = scheduleName is null
            ? _providers.Values.ToArray()
            : _providers.TryGetValue(scheduleName, out var foundProvider)
                ? [foundProvider]
                : throw new InvalidArgumentException($"Unknown schedule \"{scheduleName}\".");

        var dispatched = 0;
        foreach (var provider in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var schedule = provider.GetSchedule();
            var due = _generator.CollectDueMessages(schedule);

            foreach (var (context, initialMessage) in due)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var message = initialMessage;

                var preEvent = new PreRunEvent(schedule.Name, context, message);
                if (_dispatcher is not null)
                {
                    await _dispatcher.DispatchAsync(preEvent, cancellationToken);
                }

                message = preEvent.Message;

                try
                {
                    await _bus.DispatchEnvelopeAsync(message, [new ScheduledStamp(context)], cancellationToken);

                    object? result = message;
                    foreach (var after in schedule.AfterCallbacks)
                    {
                        result = after(context, result);
                    }

                    if (_dispatcher is not null)
                    {
                        await _dispatcher.DispatchAsync(
                            new PostRunEvent(schedule.Name, context, message, result),
                            cancellationToken);
                    }

                    dispatched++;
                }
                catch (System.Exception ex) when (ex is not OperationCanceledException)
                {
                    if (_dispatcher is not null)
                    {
                        await _dispatcher.DispatchAsync(
                            new FailureEvent(schedule.Name, context, message, ex),
                            cancellationToken);
                    }

                    throw;
                }
            }
        }

        return dispatched;
    }
}
