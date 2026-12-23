namespace Orchestra.Contracts.Clock;

public interface IClock
{
    DateTimeOffset Now { get; }
    DateTimeOffset UtcNow => Now.ToUniversalTime();
}