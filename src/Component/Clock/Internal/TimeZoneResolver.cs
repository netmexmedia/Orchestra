using InvalidTimeZoneException = Orchestra.Component.Clock.Exception.InvalidTimeZoneException;

namespace Orchestra.Component.Clock.Internal;

internal static class TimeZoneResolver
{
    public static TimeZoneInfo Resolve(string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (System.Exception ex) when (ex is TimeZoneNotFoundException or System.InvalidTimeZoneException)
        {
            throw new InvalidTimeZoneException(timeZoneId, ex);
        }
    }
}