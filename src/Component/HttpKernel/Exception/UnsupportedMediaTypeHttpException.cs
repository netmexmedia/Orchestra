using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class UnsupportedMediaTypeHttpException(string message = "Unsupported Media Type.", System.Exception? inner = null)
    : HttpException(HttpStatusCodes.UnsupportedMediaType, message, inner);