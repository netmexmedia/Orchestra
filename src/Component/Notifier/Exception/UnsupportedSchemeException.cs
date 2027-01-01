namespace Orchestra.Component.Notifier.Exception;

public class UnsupportedSchemeException(string dsn, string? name = null, IReadOnlyList<string>? supported = null)
    : LogicException(BuildMessage(dsn, name, supported))
{
    public string Dsn { get; } = dsn;

    private static string BuildMessage(string dsn, string? name, IReadOnlyList<string>? supported)
    {
        var provider = name is not null ? $" for \"{name}\"" : string.Empty;
        var schemes = supported is { Count: > 0 } ? $" Supported schemes: {string.Join(", ", supported)}." : string.Empty;
        return $"The notifier DSN \"{dsn}\" is not supported{provider}.{schemes}";
    }
}