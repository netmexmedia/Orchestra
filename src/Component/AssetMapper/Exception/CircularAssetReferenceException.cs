namespace Orchestra.Component.AssetMapper.Exception;

public class CircularAssetReferenceException : AssetMapperException
{
    public IReadOnlyList<string> ReferenceChain { get; }

    public CircularAssetReferenceException(IReadOnlyList<string> chain)
        : base($"Circular asset reference detected: {string.Join(" -> ", chain)}.")
    {
        ReferenceChain = chain;
    }
}