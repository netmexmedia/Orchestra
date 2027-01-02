using Orchestra.Contracts.Scheduler.Exception;

namespace Orchestra.Component.Scheduler.Exception;

public class SchedulerException : System.Exception, ISchedulerException
{
    public SchedulerException(string message)
        : base(message)
    {
    }

    public SchedulerException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}