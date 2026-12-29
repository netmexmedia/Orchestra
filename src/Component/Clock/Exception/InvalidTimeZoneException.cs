namespace Orchestra.Component.Clock.Exception;

public class InvalidTimeZoneException(string timeZoneId, System.Exception? innerException = null)
    : ClockException($"Unknown or invalid time zone \"{timeZoneId}\".", innerException)
{
    public string TimeZoneId { get; } = timeZoneId;
}