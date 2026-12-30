namespace Orchestra.Contracts.Messenger;

public interface IMessageHandler<in TMessage>
    where TMessage : class
{
    Task HandleAsync(TMessage message, CancellationToken cancellationToken = default);
}

public interface IMessageHandler<in TMessage, TResult>
    where TMessage : class
{
    Task<TResult> HandleAsync(TMessage message, CancellationToken cancellationToken = default);
}