namespace Orchestra.Component.Validator.Exception;

public class ConstraintDefinitionException(string message, System.Exception? innerException = null)
    : ValidatorException(message, innerException);