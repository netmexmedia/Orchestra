namespace Orchestra.Contracts.Broadcast;

public interface ITokenFactory
{
    string Create(
        IReadOnlyList<string>? subscribe = null,
        IReadOnlyList<string>? publish = null,
        IReadOnlyDictionary<string, object?>? additionalClaims = null);
}