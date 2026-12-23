namespace Orchestra.Contracts.AssetMapper;

public interface IAssetMapper
{
    string GetPublicPath(string logicalPath);
    string? ResolvePhysicalFile(string requestedPath);
}