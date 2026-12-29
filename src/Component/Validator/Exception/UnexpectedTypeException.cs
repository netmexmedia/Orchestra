namespace Orchestra.Component.Validator.Exception;

public class UnexpectedTypeException(object? value, string expectedType)
    : ValidatorException($"Expected argument of type \"{expectedType}\", \"{value?.GetType().FullName ?? "null"}\" given.");