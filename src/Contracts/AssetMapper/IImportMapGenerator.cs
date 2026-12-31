namespace Orchestra.Contracts.AssetMapper;

public interface IImportMapGenerator
{
    IReadOnlyList<ImportMapEntry> GetEntries();
    string GenerateJson(IEnumerable<string>? entrypoints = null);
    string RenderHtml(IEnumerable<string>? entrypoints = null);
}