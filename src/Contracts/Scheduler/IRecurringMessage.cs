namespace Orchestra.Contracts.Scheduler;

public interface IRecurringMessage
{
    string Id { get; }

    ITrigger Trigger { get; }

    object CreateMessage(MessageContext context);
}