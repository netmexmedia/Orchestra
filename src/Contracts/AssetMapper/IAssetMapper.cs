namespace Orchestra.Contracts.AssetMapper;

public interface IAssetMapper
{
    string GetPublicPath(string logicalPath);
    string? ResolvePhysicalFile(string requestedPath);
    MappedAsset? GetAsset(string logicalPath) => null;
    MappedAsset? GetAssetFromPublicPath(string publicPath) => null;
    IEnumerable<MappedAsset> AllAssets() => [];
}