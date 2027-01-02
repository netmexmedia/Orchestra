namespace Orchestra.Contracts.AssetMapper;

public interface IAssetCompiler
{
    bool Supports(MappedAsset asset);
    string Compile(string content, MappedAsset asset, IAssetMapper assetMapper);
}