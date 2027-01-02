namespace Orchestra.Component.Clock.Exception;

public class ClockException(string message, System.Exception? innerException = null)
    : InvalidOperationException(message, innerException), IClockException
{
}