namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record ErrorDetailsStamp(
    string ExceptionType,
    string ExceptionMessage,
    string? StackTrace,
    DateTimeOffset FailedAt) : IStamp
{
    public static ErrorDetailsStamp FromException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return new ErrorDetailsStamp(
            exception.GetType().FullName ?? exception.GetType().Name,
            exception.Message,
            exception.StackTrace,
            DateTimeOffset.UtcNow);
    }
}