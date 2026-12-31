namespace Orchestra.Contracts.Broadcast;

public interface IHub
{
    string Url { get; }

    string PublicUrl { get; }

    Task<string> PublishAsync(Update update, CancellationToken cancellationToken = default);
}