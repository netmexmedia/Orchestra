namespace Orchestra.Contracts.Mercure;

public interface IHub
{
    Task<string> PublishAsync(Update update, CancellationToken cancellationToken = default);
}