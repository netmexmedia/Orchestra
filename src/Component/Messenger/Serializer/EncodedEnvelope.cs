namespace Orchestra.Component.Messenger.Serializer;

public sealed record EncodedEnvelope(
    string Body,
    IReadOnlyDictionary<string, string> Headers);