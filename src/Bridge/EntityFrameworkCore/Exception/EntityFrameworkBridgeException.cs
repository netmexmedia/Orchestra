namespace Orchestra.Bridge.EntityFrameworkCore.Exception;

public class EntityFrameworkBridgeException : InvalidOperationException, IEntityFrameworkBridgeException
{
    public EntityFrameworkBridgeException(string message)
        : base(message)
    {
    }

    public EntityFrameworkBridgeException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}