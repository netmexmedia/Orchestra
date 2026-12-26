namespace Orchestra.Component.Scheduler.Exception;

public sealed class InvalidScheduledTaskException : System.Exception, ISchedulerException
{
    public InvalidScheduledTaskException(string message)
        : base(message)
    {
    }

    public static InvalidScheduledTaskException CannotInstantiate(Type messageType)
        => new($"Scheduled task message \"{messageType.FullName}\" must have a public parameterless constructor.");
}