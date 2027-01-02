namespace Orchestra.Contracts.Serializer.Exception;

public class NotNormalizableValueException : UnexpectedValueException
{
    public NotNormalizableValueException(
        string message,
        string? path = null,
        IReadOnlyList<string>? expectedTypes = null,
        string? currentType = null,
        System.Exception? innerException = null)
        : base(message, innerException!)
    {
        Path = path;
        ExpectedTypes = expectedTypes ?? [];
        CurrentType = currentType;
    }

    public string? Path { get; }
    public IReadOnlyList<string> ExpectedTypes { get; }
    public string? CurrentType { get; }

    public static NotNormalizableValueException CreateForUnexpectedDataType(
        string message,
        object? data,
        IReadOnlyList<string> expectedTypes,
        string? path = null,
        System.Exception? innerException = null)
    {
        var currentType = data?.GetType().Name ?? "null";
        return new NotNormalizableValueException(message, path, expectedTypes, currentType, innerException);
    }
}