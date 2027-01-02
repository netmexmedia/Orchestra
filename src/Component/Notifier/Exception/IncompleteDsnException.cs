namespace Orchestra.Component.Notifier.Exception;

public class IncompleteDsnException(string message, string? dsn = null)
    : InvalidArgumentException(message)
{
    public string? Dsn { get; } = dsn;
}