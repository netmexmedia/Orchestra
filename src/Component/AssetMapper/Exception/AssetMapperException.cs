namespace Orchestra.Component.AssetMapper.Exception;

public class AssetMapperException : System.Exception, IAssetMapperException
{
    public AssetMapperException(string message) : base(message)
    {
    }

    public AssetMapperException(string message, System.Exception innerException) : base(message, innerException)
    {
    }
}