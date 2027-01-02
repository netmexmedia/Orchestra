namespace Orchestra.Contracts.Serializer.Exception;

public class PartialDenormalizationException : SerializationException
{
    public object? Data { get; }
    public IReadOnlyList<NotNormalizableValueException> Errors { get; }

    public PartialDenormalizationException(object? data, IReadOnlyList<NotNormalizableValueException> errors)
        : base($"Failed to denormalize one or more attributes ({errors.Count} error(s)).")
    {
        Data = data;
        Errors = errors;
    }
}