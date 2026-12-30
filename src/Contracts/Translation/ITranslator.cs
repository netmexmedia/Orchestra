namespace Orchestra.Contracts.Translation;

public interface ITranslator
{
    string Locale { get; set; }

    string Trans(
        string id,
        IDictionary<string, object?>? parameters = null,
        string? domain = null,
        string? locale = null);
}