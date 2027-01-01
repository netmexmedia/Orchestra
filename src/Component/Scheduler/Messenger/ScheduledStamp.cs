using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Messenger;

public sealed record ScheduledStamp(MessageContext Context) : IStamp;