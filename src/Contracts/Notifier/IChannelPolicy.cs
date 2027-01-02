namespace Orchestra.Contracts.Notifier;

public interface IChannelPolicy
{
    IReadOnlyList<string> GetChannels(string importance);
}