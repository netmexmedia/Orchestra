namespace Orchestra.Contracts.AssetMapper;

public interface IAssetMapperRepository
{
    void AddPath(string path, string? namespacePrefix = null, bool isVendor = false);
    string? Find(string logicalPath);
    string? FindLogicalPath(string sourcePath);
    IReadOnlyDictionary<string, string> All();
}