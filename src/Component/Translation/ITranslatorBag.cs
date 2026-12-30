namespace Orchestra.Component.Translation;

public interface ITranslatorBag
{
    IMessageCatalogue GetCatalogue(string? locale = null);

    IReadOnlyList<IMessageCatalogue> GetCatalogues();
}