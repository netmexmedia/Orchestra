namespace Orchestra.Component.AssetMapper.Exception;

public class InvalidImportMapException : AssetMapperException
{
    public InvalidImportMapException(string message) : base(message)
    {
    }

    public InvalidImportMapException(string message, System.Exception innerException) : base(message, innerException)
    {
    }
}