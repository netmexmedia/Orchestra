namespace Orchestra.Component.HttpKernel.Exception;

public class BadRequestHttpException(string message, System.Exception? inner = null) : System.Exception(message, inner);
