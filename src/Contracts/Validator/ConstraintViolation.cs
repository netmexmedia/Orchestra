namespace Orchestra.Contracts.Validator;

public record ConstraintViolation(string PropertyPath, string Message, object? InvalidValue = null);
