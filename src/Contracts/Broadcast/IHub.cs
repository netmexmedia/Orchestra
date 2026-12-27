namespace Orchestra.Contracts.Broadcast;

public interface IHub
{
    Task<string> PublishAsync(Update update, CancellationToken cancellationToken = default);
}