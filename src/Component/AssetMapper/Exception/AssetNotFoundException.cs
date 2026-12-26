namespace Orchestra.Component.AssetMapper.Exception;

public class AssetNotFoundException(string logicalPath)
    : FileNotFoundException($"Asset \"{logicalPath}\" was not found.", logicalPath), IAssetMapperException
{
    public string LogicalPath { get; } = logicalPath;
}