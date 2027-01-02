namespace Orchestra.Contracts.Notifier;

public interface ITransportFactory
{
    bool Supports(string dsn);
    ITransport Create(string dsn);
}