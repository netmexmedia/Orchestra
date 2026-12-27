namespace Orchestra.Component.Clock.Exception;

public class InvalidTimeZoneException(string timeZoneId, System.Exception? innerException = null)
    : InvalidOperationException($"Unknown or invalid time zone \"{timeZoneId}\".", innerException), IClockException
{
    public string TimeZoneId { get; } = timeZoneId;
}