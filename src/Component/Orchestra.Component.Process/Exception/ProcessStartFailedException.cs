namespace Orchestra.Component.Process.Exception;

public class ProcessStartFailedException : RuntimeException
{
    public ProcessStartFailedException(string message) : base(message)
    {
    }

    public ProcessStartFailedException(string message, System.Exception innerException) : base(message, innerException)
    {
    }
}