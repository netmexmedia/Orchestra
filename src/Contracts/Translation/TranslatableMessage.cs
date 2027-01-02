namespace Orchestra.Contracts.Translation;

public sealed class TranslatableMessage : ITranslatable
{
    private readonly IReadOnlyDictionary<string, object?> _parameters;

    public string Message { get; }

    public IReadOnlyDictionary<string, object?> Parameters => _parameters;

    public string? Domain { get; }

    public TranslatableMessage(
        string message,
        IDictionary<string, object?>? parameters = null,
        string? domain = null)
    {
        ArgumentNullException.ThrowIfNull(message);
        Message = message;
        Domain = domain;
        _parameters = parameters is null
            ? new Dictionary<string, object?>(StringComparer.Ordinal)
            : new Dictionary<string, object?>(parameters, StringComparer.Ordinal);
    }

    public static TranslatableMessage T(
        string message,
        IDictionary<string, object?>? parameters = null,
        string? domain = null)
        => new(message, parameters, domain);

    public string Trans(ITranslator translator, string? locale = null)
    {
        ArgumentNullException.ThrowIfNull(translator);

        var mutableParams = _parameters.Count == 0
            ? null
            : new Dictionary<string, object?>(_parameters, StringComparer.Ordinal);

        return translator.Trans(Message, mutableParams, Domain, locale);
    }

    public override string ToString() => Message;
}