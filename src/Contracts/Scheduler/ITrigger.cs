namespace Orchestra.Contracts.Scheduler;

public interface ITrigger
{
    DateTimeOffset? GetNextRunDate(DateTimeOffset lastRun);

    string ToString();
}