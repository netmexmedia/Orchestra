namespace Orchestra.Contracts.Webhook;

public interface IRemoteEventConsumer
{
    ValueTask ConsumeAsync(RemoteEvent remoteEvent, CancellationToken cancellationToken = default);
}