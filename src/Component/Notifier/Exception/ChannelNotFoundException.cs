namespace Orchestra.Component.Notifier.Exception;

public class ChannelNotFoundException(string channelName)
    : InvalidOperationException($"Notification channel \"{channelName}\" is not registered."), INotifierException
{
    public string ChannelName { get; } = channelName;
}