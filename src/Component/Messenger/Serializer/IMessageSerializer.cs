using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Serializer;

public interface IMessageSerializer
{
    EncodedEnvelope Encode(Envelope envelope);
    Envelope Decode(EncodedEnvelope encodedEnvelope);
}