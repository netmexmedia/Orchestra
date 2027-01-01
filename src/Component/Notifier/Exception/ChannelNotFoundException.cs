namespace Orchestra.Component.Notifier.Exception;

public class ChannelNotFoundException(string channelName)
    : LogicException($"Notification channel \"{channelName}\" is not registered.")
{
    public string ChannelName { get; } = channelName;
}