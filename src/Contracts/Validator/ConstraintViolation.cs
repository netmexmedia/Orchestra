namespace Orchestra.Contracts.Validator;

public record ConstraintViolation(
    string PropertyPath,
    string Message,
    object? InvalidValue = null,
    string? Code = null,
    IReadOnlyDictionary<string, object?>? Parameters = null);