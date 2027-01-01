using System.Collections.Concurrent;
using Orchestra.Contracts.Clock;
using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler;

public sealed class MessageGenerator(IClock clock)
{
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastRuns = new();

    public IReadOnlyList<(MessageContext Context, object Message)> CollectDueMessages(ISchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        var now = _clock.UtcNow;
        var due = new List<(MessageContext Context, object Message)>();

        foreach (var recurring in schedule.RecurringMessages)
        {
            var key = $"{schedule.Name}:{recurring.Id}";
            var baseline = _lastRuns.GetOrAdd(key, _ => schedule.FirstRunAt ?? now);
            var nextRun = recurring.Trigger.GetNextRunDate(baseline);

            if (!nextRun.HasValue || now < nextRun.Value)
            {
                continue;
            }

            _lastRuns[key] = now;
            var followingRun = recurring.Trigger.GetNextRunDate(now);
            var context = new MessageContext(
                schedule.Name,
                recurring.Id,
                now,
                followingRun);

            var message = recurring.CreateMessage(context);
            foreach (var before in schedule.BeforeCallbacks)
            {
                message = before(context, message) ?? message;
            }

            due.Add((context, message));
        }

        return due;
    }

    public void ResetCheckpoints() => _lastRuns.Clear();
}