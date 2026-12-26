namespace Orchestra.Component.Validator.Exception;

public class ValidatorException(string message)
    : InvalidOperationException(message), IValidatorException;