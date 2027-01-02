namespace Orchestra.Component.Scheduler.Exception;

public sealed class InvalidArgumentException : SchedulerException
{
    public InvalidArgumentException(string message)
        : base(message)
    {
    }
}