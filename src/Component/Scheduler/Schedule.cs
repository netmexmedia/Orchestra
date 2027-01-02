using Orchestra.Component.Scheduler.Exception;
using Orchestra.Contracts.Service;
using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler;

public sealed class Schedule : ISchedule, IResettable
{
    private readonly Lock _lock = new();
    private readonly List<IRecurringMessage> _messages = [];
    private readonly List<Func<MessageContext, object?, object?>> _beforeCallbacks = [];
    private readonly List<Func<MessageContext, object?, object?>> _afterCallbacks = [];

    public Schedule(
        string name = "default",
        TimeZoneInfo? timeZone = null,
        DateTimeOffset? firstRunAt = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidArgumentException("Schedule name cannot be empty.");
        }

        Name = name;
        TimeZone = timeZone ?? TimeZoneInfo.Utc;
        FirstRunAt = firstRunAt;
    }

    public string Name { get; }

    public TimeZoneInfo TimeZone { get; }

    public DateTimeOffset? FirstRunAt { get; }

    public IReadOnlyList<IRecurringMessage> RecurringMessages
    {
        get
        {
            lock (_lock)
            {
                return _messages.ToArray();
            }
        }
    }

    public IReadOnlyList<Func<MessageContext, object?, object?>> BeforeCallbacks
    {
        get
        {
            lock (_lock)
            {
                return _beforeCallbacks.ToArray();
            }
        }
    }

    public IReadOnlyList<Func<MessageContext, object?, object?>> AfterCallbacks
    {
        get
        {
            lock (_lock)
            {
                return _afterCallbacks.ToArray();
            }
        }
    }

    public void Add(params IRecurringMessage[] messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        lock (_lock)
        {
            foreach (var message in messages)
            {
                ArgumentNullException.ThrowIfNull(message);
                _messages.Add(message);
            }
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _messages.Clear();
        }
    }

    public ISchedule Before(Func<MessageContext, object?, object?> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        lock (_lock)
        {
            _beforeCallbacks.Add(callback);
        }

        return this;
    }

    public ISchedule After(Func<MessageContext, object?, object?> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        lock (_lock)
        {
            _afterCallbacks.Add(callback);
        }

        return this;
    }

    public void Reset()
    {
        lock (_lock)
        {
            _beforeCallbacks.Clear();
            _afterCallbacks.Clear();
        }
    }
}
