namespace Orchestra.Contracts.Broadcast;

public interface IAuthorization
{
    string CreateCookieHeader(
        IReadOnlyList<string>? subscribe = null,
        IReadOnlyDictionary<string, object?>? additionalClaims = null,
        string? hubName = null);

    string CreateClearCookieHeader(string? hubName = null);

    string CreateDiscoveryHeader(string? hubName = null);
}