namespace Orchestra.Contracts.Messenger;

public interface IRetryStrategy
{
    bool IsRetryable(Envelope envelope, Exception? exception = null);
    TimeSpan GetWaitingTime(Envelope envelope, Exception? exception = null);
}