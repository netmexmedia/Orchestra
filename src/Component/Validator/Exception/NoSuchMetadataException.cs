namespace Orchestra.Component.Validator.Exception;

public class NoSuchMetadataException(string message)
    : ValidatorException(message);