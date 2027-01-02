using Orchestra.Component.Broadcast.Exception;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast.Jwt;

public sealed class StaticTokenProvider : ITokenProvider
{
    private readonly string _jwt;

    public StaticTokenProvider(string jwt)
    {
        if (string.IsNullOrWhiteSpace(jwt))
            throw new InvalidArgumentException("JWT token cannot be null or whitespace.");

        _jwt = jwt;
    }

    public string GetJwt() => _jwt;
}