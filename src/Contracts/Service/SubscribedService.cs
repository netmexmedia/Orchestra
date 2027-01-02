namespace Orchestra.Contracts.Service;

public readonly record struct SubscribedService(
    string Key,
    Type ServiceType,
    bool Nullable = false);