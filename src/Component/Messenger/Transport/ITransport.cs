namespace Orchestra.Component.Messenger.Transport;

public interface ITransport : ISender, IReceiver
{
    string Name { get; }
}