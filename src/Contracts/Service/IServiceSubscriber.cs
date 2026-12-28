namespace Orchestra.Contracts.Service;

public interface IServiceSubscriber
{
    static virtual IReadOnlyList<SubscribedService> GetSubscribedServices() => [];
}