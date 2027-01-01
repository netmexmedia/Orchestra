namespace Orchestra.Component.Scheduler.Exception;

public sealed class LogicException : SchedulerException
{
    public LogicException(string message)
        : base(message)
    {
    }
}