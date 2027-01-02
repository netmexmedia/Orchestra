namespace Orchestra.Component.Validator.Exception;

public class ValidatorException(string message, System.Exception? innerException = null)
    : InvalidOperationException(message, innerException), IValidatorException;