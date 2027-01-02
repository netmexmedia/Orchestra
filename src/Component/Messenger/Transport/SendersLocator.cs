using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Transport;

public sealed class SendersLocator : ISenderLocator
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, List<(string Alias, ISender Sender)>> _senders = new();

    public void AddSender(Type messageType, string alias, ISender sender)
    {
        ArgumentNullException.ThrowIfNull(messageType);
        ArgumentException.ThrowIfNullOrWhiteSpace(alias);
        ArgumentNullException.ThrowIfNull(sender);

        lock (_lock)
        {
            if (!_senders.TryGetValue(messageType, out var list))
            {
                list = [];
                _senders[messageType] = list;
            }

            list.Add((alias, sender));
        }
    }

    public IReadOnlyDictionary<string, ISender> GetSenders(Envelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var messageType = envelope.Message.GetType();
        var result = new Dictionary<string, ISender>(StringComparer.Ordinal);

        lock (_lock)
        {
            foreach (var (registeredType, list) in _senders)
            {
                if (registeredType == messageType || registeredType.IsAssignableFrom(messageType))
                {
                    foreach (var (alias, sender) in list)
                    {
                        result[alias] = sender;
                    }
                }
            }
        }

        return result;
    }
}