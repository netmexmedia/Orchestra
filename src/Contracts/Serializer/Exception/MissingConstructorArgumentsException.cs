namespace Orchestra.Contracts.Serializer.Exception;

public class MissingConstructorArgumentsException : SerializationException
{
    public MissingConstructorArgumentsException(string message, Type targetType, IReadOnlyList<string> missingArguments)
        : base(message)
    {
        TargetType = targetType;
        MissingArguments = missingArguments;
    }

    public Type TargetType { get; }
    public IReadOnlyList<string> MissingArguments { get; }
}