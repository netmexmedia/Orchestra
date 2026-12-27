namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record DelayStamp(TimeSpan Delay) : IStamp
{
    public static DelayStamp FromMilliseconds(int milliseconds)
        => new(TimeSpan.FromMilliseconds(milliseconds));

    public static DelayStamp FromSeconds(int seconds)
        => new(TimeSpan.FromSeconds(seconds));
}