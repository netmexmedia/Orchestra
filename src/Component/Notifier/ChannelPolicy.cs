using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier;

public class ChannelPolicy : IChannelPolicy
{
    private readonly Dictionary<string, IReadOnlyList<string>> _policy;

    public ChannelPolicy(IDictionary<string, IReadOnlyList<string>>? policy = null)
    {
        _policy = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);

        if (policy is not null)
        {
            foreach (var (importance, channels) in policy)
            {
                if (string.IsNullOrWhiteSpace(importance))
                    throw new InvalidArgumentException("Importance level in ChannelPolicy cannot be empty.");

                _policy[importance] = channels?.ToArray() ?? [];
            }
        }
        else
        {
            _policy[NotificationImportance.Urgent] = [NotifierConstants.ChatChannelName, NotifierConstants.SmsChannelName, NotifierConstants.EmailChannelName];
            _policy[NotificationImportance.High] = [NotifierConstants.ChatChannelName, NotifierConstants.EmailChannelName];
            _policy[NotificationImportance.Medium] = [NotifierConstants.EmailChannelName];
            _policy[NotificationImportance.Low] = [NotifierConstants.EmailChannelName];
        }
    }

    public IReadOnlyList<string> GetChannels(string importance)
    {
        if (string.IsNullOrWhiteSpace(importance))
            return [];

        return _policy.TryGetValue(importance, out var channels) ? channels : [];
    }
}