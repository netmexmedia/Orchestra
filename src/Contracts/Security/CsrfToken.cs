namespace Orchestra.Contracts.Security;

public sealed record CsrfToken(string Id, string Value);