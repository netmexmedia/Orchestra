using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Transport;

public interface ISenderLocator
{
    IReadOnlyDictionary<string, ISender> GetSenders(Envelope envelope);
}