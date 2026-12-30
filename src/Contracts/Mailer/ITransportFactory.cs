namespace Orchestra.Contracts.Mailer;

public interface ITransportFactory
{
    ITransport Create(string dsn);
    bool Supports(string dsn);
}