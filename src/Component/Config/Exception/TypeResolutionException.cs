namespace Orchestra.Component.Config.Exception;

public class TypeResolutionException : InvalidOperationException, IConfigException
{
    public string TypeName { get; }

    public TypeResolutionException(string typeName, string message)
        : base(message)
    {
        TypeName = typeName;
    }
}