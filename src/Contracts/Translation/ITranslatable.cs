namespace Orchestra.Contracts.Translation;

public interface ITranslatable
{
    string Trans(ITranslator translator, string? locale = null);
}