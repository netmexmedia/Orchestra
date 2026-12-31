using Orchestra.Component.Broadcast.Exception;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast.Jwt;

public sealed class FactoryTokenProvider(
    ITokenFactory tokenFactory,
    IReadOnlyList<string>? subscribe = null,
    IReadOnlyList<string>? publish = null,
    IReadOnlyDictionary<string, object?>? additionalClaims = null) : ITokenProvider
{
    private readonly ITokenFactory _tokenFactory = tokenFactory ?? throw new InvalidArgumentException("TokenFactory cannot be null.");

    public string GetJwt() => _tokenFactory.Create(subscribe, publish, additionalClaims);
}