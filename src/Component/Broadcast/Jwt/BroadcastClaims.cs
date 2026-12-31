namespace Orchestra.Component.Broadcast.Jwt;

public sealed record BroadcastClaims(
    IReadOnlyList<string> Subscribe,
    IReadOnlyList<string> Publish,
    DateTimeOffset? ExpiresAt = null,
    DateTimeOffset? NotBefore = null,
    DateTimeOffset? IssuedAt = null);